using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesEntitiesSoft;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementEntitiesSoft;

public class WorkOrderDetailImageService : IWorkOrderDetailImageService
{
    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly IFileStorage _files;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly ImgSetting _images;

    public WorkOrderDetailImageService(
        DataContext context,
        ITransactionManager transaction,
        IUserHelper users,
        IFileStorage files,
        HttpErrorHandler errors,
        IStringLocalizer localizer,
        IOptions<ImgSetting> images)
    {
        _context = context;
        _transaction = transaction;
        _users = users;
        _files = files;
        _errors = errors;
        _localizer = localizer;
        _images = images.Value;
    }

    public async Task<ActionResponse<IEnumerable<WorkOrderDetailImage>>> GetAsync(Guid workOrderDetailId, WorkOrderImageType imageType, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user == null)
                return Fail<IEnumerable<WorkOrderDetailImage>>(nameof(Resource.Generic_AuthIdFail));

            if (!await CanAccessAsync(workOrderDetailId, user))
                return Fail<IEnumerable<WorkOrderDetailImage>>(nameof(Resource.Generic_IdNotFound));

            var images = await _context.WorkOrderDetailImages
                .AsNoTracking()
                .Where(image => image.WorkOrderDetailId == workOrderDetailId
                             && image.ImageType == imageType
                             && image.CorporationId == user.CorporationId)
                .OrderBy(image => image.DateCreated)
                .ToListAsync();

            foreach (var image in images)
            {
                image.ImageFullPath = await GetImageUrlAsync(image.Imagen, imageType);
            }

            return Success<IEnumerable<WorkOrderDetailImage>>(images);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderDetailImage>>(exception);
        }
    }

    public async Task<ActionResponse<WorkOrderDetailImage>> AddAsync(WorkOrderDetailImageDTO model, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<WorkOrderDetailImage>(nameof(Resource.Generic_AuthIdFail));

        if (string.IsNullOrWhiteSpace(model.ImgBase64))
            return Fail<WorkOrderDetailImage>(nameof(Resource.Generic_InvalidModel));

        var detail = await GetEditableDetailAsync(model.WorkOrderDetailId, user.CorporationId!.Value);

        if (detail == null || !await CanAccessAsync(detail.WorkOrderDetailId, user))
            return Fail<WorkOrderDetailImage>(nameof(Resource.Generic_IdNotFound));

        // Maximo 2 fotos por tipo (2 del antes y 2 del despues) en cada item de la orden.
        int current = await _context.WorkOrderDetailImages
            .CountAsync(image => image.WorkOrderDetailId == model.WorkOrderDetailId
                              && image.ImageType == model.ImageType
                              && image.CorporationId == user.CorporationId!.Value);
        if (current >= 2)
        {
            return new ActionResponse<WorkOrderDetailImage>
            {
                WasSuccess = false,
                Message = "Solo se permiten 2 fotos por tipo (antes / despues)."
            };
        }

        await _transaction.BeginTransactionAsync();
        string? storedName = null;
        try
        {
            storedName = await SaveImageAsync(model.ImgBase64, model.ImageType);

            var image = new WorkOrderDetailImage
            {
                WorkOrderDetailImageId = Guid.Empty,
                WorkOrderDetailId = model.WorkOrderDetailId,
                ImageType = model.ImageType,
                Imagen = storedName,
                DateCreated = DateTime.UtcNow,
                RegisterByName = $"{user.FirstName} {user.LastName}",
                CorporationId = user.CorporationId!.Value
            };

            _context.WorkOrderDetailImages.Add(image);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            image.ImageFullPath = await GetImageUrlAsync(image.Imagen, image.ImageType);
            return Success(image);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            await RemoveImageAsync(storedName, model.ImageType);
            return await _errors.HandleErrorAsync<WorkOrderDetailImage>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid imageId, string username)
    {
        var user = await GetCorporateUserAsync(username);

        if (user == null)
            return Fail<bool>(nameof(Resource.Generic_AuthIdFail));

        var image = await _context.WorkOrderDetailImages
            .FirstOrDefaultAsync(item => item.WorkOrderDetailImageId == imageId
                                      && item.CorporationId == user.CorporationId);

        if (image == null)
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));

        var detail = await GetEditableDetailAsync(image.WorkOrderDetailId, user.CorporationId!.Value);

        if (detail == null || !await CanAccessAsync(detail.WorkOrderDetailId, user))
            return Fail<bool>(nameof(Resource.Generic_IdNotFound));

        await _transaction.BeginTransactionAsync();
        try
        {
            _context.WorkOrderDetailImages.Remove(image);
            await _transaction.SaveChangesAsync();
            await RemoveImageAsync(image.Imagen, image.ImageType);
            await _transaction.CommitTransactionAsync();

            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    // Un tecnico solo entra a sus propios servicios; el personal del taller a todos.
    private async Task<bool> CanAccessAsync(Guid workOrderDetailId, User user)
    {
        bool isTechnician = await _context.UserRoleDetails.AnyAsync(role =>
            role.UserId == user.Id
            && role.UserType == UserType.Technician);

        if (!isTechnician) return true;

        return await _context.WorkOrderDetails.AnyAsync(item =>
            item.WorkOrderDetailId == workOrderDetailId
            && item.CorporationId == user.CorporationId
            && item.Technician!.UserName == user.UserName);
    }

    private async Task<WorkOrderDetail?> GetEditableDetailAsync(Guid workOrderDetailId, int corporationId)
    {
        return await _context.WorkOrderDetails
            .Include(item => item.WorkOrder)
            .FirstOrDefaultAsync(item => item.WorkOrderDetailId == workOrderDetailId
                                      && item.CorporationId == corporationId
                                      && item.WorkOrder!.Status != WorkOrderStatus.Done
                                      && item.WorkOrder!.Status != WorkOrderStatus.Cancelled);
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }

    private string ContainerFor(WorkOrderImageType imageType)
    {
        // Se reutilizan los dos contenedores existentes: Before -> ImgDamages, After -> ImgSpareParts.
        return imageType == WorkOrderImageType.Before
            ? _images.ImgDamages
            : _images.ImgSpareParts;
    }

    private async Task<string> SaveImageAsync(string base64, WorkOrderImageType imageType)
    {
        string name = $"{Guid.NewGuid()}.jpg";
        return await _files.SaveImageAsync(Convert.FromBase64String(base64), name, ContainerFor(imageType));
    }

    private async Task RemoveImageAsync(string? name, WorkOrderImageType imageType)
    {
        if (!string.IsNullOrWhiteSpace(name))
            await _files.RemoveFileAsync(ContainerFor(imageType), name);
    }

    private async Task<string> GetImageUrlAsync(string? name, WorkOrderImageType imageType)
    {
        return string.IsNullOrWhiteSpace(name)
            ? _images.ImgNoImage
            : await _files.GetBlobSasUrlAsync(name, ContainerFor(imageType), TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
    }

    private ActionResponse<T> Fail<T>(string resourceName)
    {
        return new ActionResponse<T>
        {
            WasSuccess = false,
            Message = _localizer[resourceName]
        };
    }

    private static ActionResponse<T> Success<T>(T result)
    {
        return new ActionResponse<T>
        {
            WasSuccess = true,
            Result = result
        };
    }
}
