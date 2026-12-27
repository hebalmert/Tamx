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

public class WorkOrderEntryPhotoService : IWorkOrderEntryPhotoService
{
    private const int MaxDamagePhotos = 12;

    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _users;
    private readonly IFileStorage _files;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;
    private readonly ImgSetting _images;

    public WorkOrderEntryPhotoService(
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

    public async Task<ActionResponse<IEnumerable<WorkOrderEntryPhotoDTO>>> GetAsync(Guid workOrderId, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<IEnumerable<WorkOrderEntryPhotoDTO>>(nameof(Resource.Generic_AuthIdFail));
            }

            var photos = await _context.WorkOrderEntryPhotos
                .AsNoTracking()
                .Where(photo => photo.WorkOrderId == workOrderId && photo.CorporationId == corporationId)
                .OrderBy(photo => photo.View)
                .ThenBy(photo => photo.DateCreated)
                .ToListAsync();

            var result = new List<WorkOrderEntryPhotoDTO>();

            foreach (var photo in photos)
            {
                result.Add(new WorkOrderEntryPhotoDTO
                {
                    Id = photo.WorkOrderEntryPhotoId,
                    WorkOrderId = photo.WorkOrderId,
                    View = photo.View,
                    DateCreated = photo.DateCreated,
                    Url = await _files.GetBlobSasUrlAsync(photo.Imagen, _images.ImgDamages, TimeSpan.FromMinutes(30))
                });
            }

            return Success<IEnumerable<WorkOrderEntryPhotoDTO>>(result);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<WorkOrderEntryPhotoDTO>>(exception);
        }
    }

    public async Task<ActionResponse<bool>> AddAsync(WorkOrderEntryPhotoDTO model, string username)
    {
        string? storedName = null;

        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            }

            if (string.IsNullOrWhiteSpace(model.ImgBase64) || !Enum.IsDefined(model.View))
            {
                return Fail<bool>(nameof(Resource.Generic_InvalidModel));
            }

            bool orderIsOpen = await _context.WorkOrders.AnyAsync(order =>
                order.WorkOrderId == model.WorkOrderId
                && order.CorporationId == corporationId
                && order.Status != WorkOrderStatus.Done
                && order.Status != WorkOrderStatus.Cancelled);

            if (!orderIsOpen) return Fail<bool>(nameof(Resource.Generic_IdNotFound));

            //Una foto por vista; de golpes hasta el tope
            int current = await _context.WorkOrderEntryPhotos.CountAsync(photo =>
                photo.WorkOrderId == model.WorkOrderId
                && photo.CorporationId == corporationId
                && photo.View == model.View);

            if (current >= (model.View == EntryPhotoView.Damage ? MaxDamagePhotos : 1))
            {
                return Fail<bool>(nameof(Resource.WorkOrder_PhotoTaken));
            }

            storedName = await _files.SaveImageAsync(
                Convert.FromBase64String(model.ImgBase64),
                $"{Guid.NewGuid()}.jpg",
                _images.ImgDamages);

            await _transaction.BeginTransactionAsync();
            _context.WorkOrderEntryPhotos.Add(new WorkOrderEntryPhoto
            {
                WorkOrderId = model.WorkOrderId,
                View = model.View,
                Imagen = storedName,
                DateCreated = DateTime.UtcNow,
                RegisterByName = $"{user.FirstName} {user.LastName}".Trim(),
                CorporationId = corporationId
            });
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();

            //Si no quedo el registro, no queda el archivo suelto
            if (storedName != null) await _files.RemoveFileAsync(_images.ImgDamages, storedName);

            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var user = await GetCorporateUserAsync(username);

            if (user?.CorporationId is not int corporationId)
            {
                return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
            }

            var photo = await _context.WorkOrderEntryPhotos
                .Include(item => item.WorkOrder)
                .FirstOrDefaultAsync(item => item.WorkOrderEntryPhotoId == id && item.CorporationId == corporationId);

            if (photo == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));

            //Recibida la orden, las fotos son la prueba de como entro el vehiculo
            if (photo.WorkOrder!.Status != WorkOrderStatus.Draft)
            {
                return Fail<bool>(nameof(Resource.WorkOrder_PhotoLocked));
            }

            await _transaction.BeginTransactionAsync();
            _context.WorkOrderEntryPhotos.Remove(photo);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            await _files.RemoveFileAsync(_images.ImgDamages, photo.Imagen);

            return Success(true);
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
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
