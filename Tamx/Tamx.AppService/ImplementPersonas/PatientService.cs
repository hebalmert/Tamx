using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Extensions;
using Tamx.AppInfra.Mappings;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacePersonas;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
using Tamx.DomainLogic.SettingModels;
using Tamx.xFiles.FileHelper;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace Tamx.AppService.ImplementPersonas;

public class PatientService : IPatientService
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly IMapperService _mapper;
    private readonly ITransactionManager _transaction;
    private readonly HttpErrorHandler _errors;
    private readonly IFileStorage _files;
    private readonly IUserHelper _users;
    private readonly IStringLocalizer _localizer;
    private readonly ImgSetting _images;

    public PatientService(DataContext context, IHttpContextAccessor httpContextAccessor, IMapperService mapper,
        ITransactionManager transaction, HttpErrorHandler errors, IFileStorage files, IUserHelper users,
        IStringLocalizer localizer, IOptions<ImgSetting> images)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
        _mapper = mapper;
        _transaction = transaction;
        _errors = errors;
        _files = files;
        _users = users;
        _localizer = localizer;
        _images = images.Value;
    }

    public async Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username, string? filter)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<IEnumerable<GuidItemModel>>(nameof(Resource.Generic_AuthIdFail));
            var query = _context.Patients.AsNoTracking().Where(x => x.CorporationId == owner.CorporationId && x.Active);
            if (!string.IsNullOrWhiteSpace(filter))
                query = query.Where(x => EF.Functions.Like(x.FirstName, $"%{filter}%") || EF.Functions.Like(x.LastName, $"%{filter}%"));
            var result = await query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
                .Select(x => new GuidItemModel { Value = x.PatientId, Name = x.FirstName + " " + x.LastName }).ToListAsync();
            result.Insert(0, new GuidItemModel { Value = Guid.Empty, Name = _localizer["Select_Patient"] });
            return Success<IEnumerable<GuidItemModel>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<GuidItemModel>>(ex);
        }
    }

    public async Task<ActionResponse<IEnumerable<Patient>>> GetAsync(PaginationDTO pagination, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<IEnumerable<Patient>>(nameof(Resource.Generic_AuthIdFail));
            var query = _context.Patients.AsNoTracking().Where(x => x.CorporationId == owner.CorporationId);
            if (!string.IsNullOrWhiteSpace(pagination.Filter))
            {
                string filter = pagination.Filter.Trim();
                query = query.Where(x => EF.Functions.Like(x.FirstName, $"%{filter}%") || EF.Functions.Like(x.LastName, $"%{filter}%") || EF.Functions.Like(x.Document, $"%{filter}%") || EF.Functions.Like(x.Email, $"%{filter}%"));
            }
            await _httpContextAccessor.HttpContext!.InsertParameterPagination(query, pagination.RecordsNumber);
            var result = await query.OrderBy(x => x.FirstName).ThenBy(x => x.LastName).Paginate(pagination).ToListAsync();
            await Task.WhenAll(result.Select(async x => x.ImageFullPath = await GetImageUrlAsync(x.Imagen)));
            return Success<IEnumerable<Patient>>(result);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Patient>>(ex);
        }
    }

    public async Task<ActionResponse<Patient>> GetAsync(Guid id, string username)
    {
        try
        {
            var owner = await GetCorporateUserAsync(username);
            if (owner == null) return Fail<Patient>(nameof(Resource.Generic_AuthIdFail));
            var model = await _context.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.PatientId == id && x.CorporationId == owner.CorporationId);
            if (model == null) return Fail<Patient>(nameof(Resource.Generic_IdNotFound));
            model.ImageFullPath = await GetImageUrlAsync(model.Imagen);
            return Success(model);
        }
        catch (Exception ex)
        {
            return await _errors.HandleErrorAsync<Patient>(ex);
        }
    }

    public async Task<ActionResponse<Patient>> AddAsync(Patient model, string username)
    {
        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<Patient>(nameof(Resource.Generic_AuthIdFail));
        await _transaction.BeginTransactionAsync();
        try
        {
            model.PatientId = Guid.Empty;
            model.CorporationId = corporationId;
            model.DateCreated = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(model.ImgBase64)) model.Imagen = await SaveImageAsync(model.ImgBase64, null);
            _context.Patients.Add(model);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(model);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            if (!string.IsNullOrWhiteSpace(model.Imagen)) await RemoveImageAsync(model.Imagen);
            return await _errors.HandleErrorAsync<Patient>(ex);
        }
    }

    public async Task<ActionResponse<Patient>> UpdateAsync(Patient model, string username)
    {
        var owner = await GetCorporateUserAsync(username);
        if (owner?.CorporationId is not int corporationId) return Fail<Patient>(nameof(Resource.Generic_AuthIdFail));
        var current = await _context.Patients.AsNoTracking().FirstOrDefaultAsync(x => x.PatientId == model.PatientId && x.CorporationId == corporationId);
        if (current == null) return Fail<Patient>(nameof(Resource.Generic_IdNotFound));
        await _transaction.BeginTransactionAsync();
        try
        {
            var updated = _mapper.Map<Patient, Patient>(model);
            updated.CorporationId = corporationId;
            updated.DateCreated = current.DateCreated;
            updated.Imagen = current.Imagen;
            if (!string.IsNullOrWhiteSpace(model.ImgBase64)) updated.Imagen = await SaveImageAsync(model.ImgBase64, current.Imagen);
            _context.Patients.Update(updated);
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();
            return Success(updated);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<Patient>(ex);
        }
    }

    public async Task<ActionResponse<bool>> DeleteAsync(Guid id, string username)
    {
        var owner = await GetCorporateUserAsync(username);
        if (owner == null) return Fail<bool>(nameof(Resource.Generic_AuthIdFail));
        var model = await _context.Patients.FirstOrDefaultAsync(x => x.PatientId == id && x.CorporationId == owner.CorporationId);
        if (model == null) return Fail<bool>(nameof(Resource.Generic_IdNotFound));
        await _transaction.BeginTransactionAsync();
        try
        {
            _context.Patients.Remove(model);
            await _transaction.SaveChangesAsync();
            await RemoveImageAsync(model.Imagen);
            await _transaction.CommitTransactionAsync();
            return Success(true);
        }
        catch (Exception ex)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<bool>(ex);
        }
    }

    private async Task<User?> GetCorporateUserAsync(string username)
    {
        var user = await _users.GetUserByUserNameAsync(username);
        return user?.CorporationId == null ? null : user;
    }
    private async Task<string> SaveImageAsync(string base64, string? currentName) => await _files.SaveImageAsync(Convert.FromBase64String(base64), currentName ?? $"{Guid.NewGuid()}.jpg", _images.ImgPatients);
    private async Task RemoveImageAsync(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            await _files.RemoveFileAsync(_images.ImgPatients, name);
        }
    }
    private async Task<string> GetImageUrlAsync(string? name) => string.IsNullOrWhiteSpace(name) ? _images.ImgNoImage : await _files.GetBlobSasUrlAsync(name, _images.ImgPatients, TimeSpan.FromMinutes(3)) ?? _images.ImgNoImage;
    private ActionResponse<T> Fail<T>(string resourceName) => new() { WasSuccess = false, Message = _localizer[resourceName] };
    private static ActionResponse<T> Success<T>(T result) => new() { WasSuccess = true, Result = result };
}
