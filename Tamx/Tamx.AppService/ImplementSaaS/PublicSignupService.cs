using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.Transactions;
using Tamx.AppInfra.UserHelper;
using Tamx.AppInfra;
using Tamx.AppService.ImplementEmails;
using Tamx.AppService.InterfaceSaaS;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.EntitiesSaaSDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;
using Tamx.xLanguage.Resources;
using Tamx.xNotification.Interfaces;

namespace Tamx.AppService.ImplementSaaS;

//El taller abre su propia cuenta desde la pagina publica. Nada de lo que decide el plan viene del formulario
public class PublicSignupService : IPublicSignupService
{
    private readonly DataContext _context;
    private readonly ITransactionManager _transaction;
    private readonly IUserHelper _userHelper;
    private readonly IEmailHelper _emailHelper;
    private readonly HttpErrorHandler _errors;
    private readonly IStringLocalizer _localizer;

    public PublicSignupService(
        DataContext context,
        ITransactionManager transaction,
        IUserHelper userHelper,
        IEmailHelper emailHelper,
        HttpErrorHandler errors,
        IStringLocalizer localizer)
    {
        _context = context;
        _transaction = transaction;
        _userHelper = userHelper;
        _emailHelper = emailHelper;
        _errors = errors;
        _localizer = localizer;
    }

    public async Task<ActionResponse<LandingDTO>> GetLandingAsync()
    {
        try
        {
            List<PublicPlanDTO> plans = await _context.SoftPlans
                .AsNoTracking()
                .Where(x => x.Active && x.ShowOnPage)
                .OrderBy(x => x.Price)
                .Select(x => new PublicPlanDTO
                {
                    SoftPlanId = x.SoftPlanId,
                    Name = x.Name!,
                    Price = x.Price,
                    Months = x.Meses,
                    WorkshopLimit = x.WorkshopLimit,
                    VehicleLimit = x.VehicleLimit
                })
                .ToListAsync();

            PlatformSetting? setting = await _context.PlatformSettings.AsNoTracking().FirstOrDefaultAsync();

            return Success(new LandingDTO
            {
                Plans = plans,
                UsdToCop = setting?.UsdToCop ?? 0,
                SalesPhone = setting?.SalesPhone,
                SalesEmail = setting?.SalesEmail
            });
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<LandingDTO>(exception);
        }
    }

    public Task<ActionResponse<PlatformTermsDTO>> GetTermsAsync()
        => Task.FromResult(Success(new PlatformTermsDTO
        {
            Version = PlatformTermsConsent.Version,
            Text = PlatformTermsConsent.Text
        }));

    public async Task<ActionResponse<IEnumerable<Country>>> CountriesComboAsync()
    {
        try
        {
            List<Country> countries = await _context.Countries
                .AsNoTracking()
                .OrderBy(x => x.Name)
                .ToListAsync();

            countries.Insert(0, new Country { CountryId = 0, Name = _localizer[nameof(Resource.Signup_SelectCountry)] });

            return Success<IEnumerable<Country>>(countries);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<IEnumerable<Country>>(exception);
        }
    }

    public async Task<ActionResponse<bool>> EmailIsFreeAsync(string? email)
    {
        try
        {
            bool free = !string.IsNullOrWhiteSpace(email) && await _userHelper.GetUserByEmailAsync(email.Trim()) == null;

            return Success(free);
        }
        catch (Exception exception)
        {
            return await _errors.HandleErrorAsync<bool>(exception);
        }
    }

    public async Task<ActionResponse<SignupResultDTO>> RegisterAsync(SignupRequestDTO model, string frontUrl, string? sourceIp, string? userAgent)
    {
        User user;
        SignupResultDTO result;

        await _transaction.BeginTransactionAsync();
        try
        {
            //Validaciones
            string? error = await ValidateAsync(model);
            if (error != null) return await FailRollbackAsync(error);

            SoftPlan? plan = await _context.SoftPlans
                .AsNoTracking()
                .Where(x => x.Active && x.ShowOnPage && x.Price == 0)
                .OrderByDescending(x => x.Meses)
                .FirstOrDefaultAsync();
            if (plan == null) return await FailRollbackAsync(nameof(Resource.Signup_NoFreePlan));

            //Corporacion: las fechas en hora local, el login compara con DateTime.Today
            string phone = $"{model.CodeCountry.Trim()} {model.CodeNumber.Trim()} {model.PhoneNumber.Trim()}";
            Corporation corporation = new()
            {
                Name = model.CorporationName.Trim(),
                NroDocument = model.CorporationDocument.Trim(),
                Phone = phone,
                Address = model.Address.Trim(),
                CountryId = model.CountryId,
                SoftPlanId = plan.SoftPlanId,
                DateStart = DateTime.Today,
                DateEnd = DateTime.Today.AddMonths(plan.Meses),
                Active = true
            };
            _context.Corporations.Add(corporation);
            await _transaction.SaveChangesAsync();

            //Lo minimo para trabajar: consecutivos y el primer taller
            _context.Registers.Add(new Register { CorporationId = corporation.CorporationId });
            _context.Workshops.Add(new Workshop
            {
                Name = "Principal",
                Address = corporation.Address,
                CodeCountry = model.CodeCountry.Trim(),
                CodeNumber = model.CodeNumber.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                Active = true,
                DateCreated = DateTime.UtcNow,
                CorporationId = corporation.CorporationId
            });

            //Administrador del taller
            Manager manager = new()
            {
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),
                NroDocument = model.Document.Trim(),
                CodeCountry = model.CodeCountry.Trim(),
                CodeNumber = model.CodeNumber.Trim(),
                PhoneNumber = model.PhoneNumber.Trim(),
                Address = corporation.Address,
                Email = model.Email.Trim(),
                UserName = model.UserName.Trim(),
                CorporationId = corporation.CorporationId,
                Job = _localizer[nameof(Resource.Signup_Job)],
                UserType = UserType.Administrator,
                Active = true
            };
            _context.Managers.Add(manager);
            await _transaction.SaveChangesAsync();

            user = await _userHelper.AddUserUsuarioAsync(manager.FirstName, manager.LastName, manager.UserName, manager.Email,
                manager.FullPhone, manager.Address, manager.Job, manager.CorporationId, string.Empty, "Manager", true, manager.UserType);
            if (user == null) return await FailRollbackAsync(nameof(Resource.Generic_UserCreationFail));

            //Constancia de lo aceptado
            _context.CorporationConsents.Add(new CorporationConsent
            {
                CorporationId = corporation.CorporationId,
                Version = PlatformTermsConsent.Version,
                AcceptedText = PlatformTermsConsent.Text,
                AcceptedAtUtc = DateTime.UtcNow,
                UserId = user.Id,
                AcceptedByName = Cut($"{manager.FirstName} {manager.LastName}", 150),
                AcceptedByEmail = manager.Email,
                SourceIp = Cut(sourceIp, 64),
                UserAgent = Cut(userAgent, 512)
            });
            await _transaction.SaveChangesAsync();
            await _transaction.CommitTransactionAsync();

            result = new SignupResultDTO
            {
                CorporationName = corporation.Name!,
                PlanName = plan.Name!,
                ValidUntil = corporation.DateEnd,
                Email = manager.Email,
                UserName = manager.UserName
            };
        }
        catch (Exception exception)
        {
            await _transaction.RollbackTransactionAsync();
            return await _errors.HandleErrorAsync<SignupResultDTO>(exception);
        }

        //La cuenta ya quedo creada: si el correo falla no se devuelve error
        result.EmailSent = await SendActivationEmailAsync(user, frontUrl);

        return Success(result);
    }

    private async Task<string?> ValidateAsync(SignupRequestDTO model)
    {
        if (!model.AcceptedTerms || model.AcceptedTermsVersion != PlatformTermsConsent.Version) return nameof(Resource.Signup_MustAccept);
        if (!PhoneParts.IsComplete(model.CodeCountry, model.CodeNumber, model.PhoneNumber)) return nameof(Resource.Validation_PhoneParts);
        if (!await _context.Countries.AnyAsync(x => x.CountryId == model.CountryId)) return nameof(Resource.Signup_SelectCountry);

        string name = model.CorporationName.Trim();
        string document = model.CorporationDocument.Trim();
        if (await _context.Corporations.AnyAsync(x => x.Name == name || x.NroDocument == document)) return nameof(Resource.Signup_WorkshopExists);

        string userName = model.UserName.Trim();
        bool userNameUsed = await _userHelper.GetUserByUserNameAsync(userName) != null
            || await _context.Usuarios.AnyAsync(x => x.UserName == userName)
            || await _context.Managers.AnyAsync(x => x.UserName == userName)
            || await _context.Technicians.AnyAsync(x => x.UserName == userName)
            || await _context.Clients.AnyAsync(x => x.UserName == userName);
        if (userNameUsed) return nameof(Resource.Generic_UserNameAlreadyUsed);

        if (await _userHelper.GetUserByEmailAsync(model.Email.Trim()) != null) return nameof(Resource.Generic_EmailAlreadyUsed);

        return null;
    }

    private async Task<bool> SendActivationEmailAsync(User user, string frontUrl)
    {
        try
        {
            string token = await _userHelper.GenerateEmailConfirmationTokenAsync(user);
            string link = $"{frontUrl}/api/accounts/ConfirmEmail?userid={user.Id}&token={token}";
            string body = LocalizedEmailTemplateFactory.BuildAccountActivation(_localizer, user.FirstName, user.LastName, user.UserName, user.Pass, link);

            var response = await _emailHelper.ConfirmarCuenta(user.Email!, $"{user.FirstName} {user.LastName}", _localizer["AccountActivation_Subject"], body);

            return response.IsSuccess;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string Cut(string? value, int length)
        => value is null ? string.Empty : value.Length <= length ? value : value[..length];

    private async Task<ActionResponse<SignupResultDTO>> FailRollbackAsync(string resourceName)
    {
        await _transaction.RollbackTransactionAsync();
        return new ActionResponse<SignupResultDTO> { WasSuccess = false, Message = _localizer[resourceName] };
    }

    private static ActionResponse<T> Success<T>(T result)
        => new() { WasSuccess = true, Result = result };
}
