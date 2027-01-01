using Microsoft.EntityFrameworkCore;
using Tamx.AppBack.LoadCountries;
using Tamx.AppInfra;
using Tamx.AppInfra.UserHelper;
using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppBack.Data;

public class SeedDb
{
    private readonly DataContext _context;
    private readonly IApiService _apiService;
    private readonly IUserHelper _userHelper;

    public SeedDb(DataContext context, IApiService apiService, IUserHelper userHelper)
    {
        _context = context;
        _apiService = apiService;
        _userHelper = userHelper;
    }

    public async Task SeedAsync()
    {
        await _context.Database.EnsureCreatedAsync();
        LogDatabaseTarget();
        await RunSeedStepAsync("Roles", CheckRolesAsync);
        await RunSeedStepAsync("Countries", CheckCountries);
        await RunSeedStepAsync("SoftPlans", CheckSoftPlan);
        await RunSeedStepAsync("PublicPlans", CheckPublicPlansAsync);
        await RunSeedStepAsync("LatinCountries", CheckLatinCountriesAsync);
        await RunSeedStepAsync("Corporation", CheckCorporationAsync);
        await RunSeedStepAsync("Registers", CheckRegistersAsync);
        await RunSeedStepAsync("Workshops", CheckWorkshopsAsync);
        await RunSeedStepAsync("OrderParts", CheckOrderPartsAsync);
        await RunSeedStepAsync("AdminUser", () => CheckUserAsync("Nexxtplanet", "TrialPro", "hebalmert", "nexxtplanet.soft@gmail.com", "+1 786 503", UserType.Admin));
        await LogSeedCountsAsync();
    }

    //Cada corporacion arranca con un taller y lo que no tenga taller queda en el primero
    private async Task CheckWorkshopsAsync()
    {
        List<Corporation> corporations = await _context.Corporations.AsNoTracking().ToListAsync();

        foreach (Corporation corporation in corporations)
        {
            int corporationId = corporation.CorporationId;
            Workshop? workshop = await _context.Workshops
                .Where(x => x.CorporationId == corporationId)
                .OrderBy(x => x.DateCreated)
                .FirstOrDefaultAsync();

            if (workshop == null)
            {
                workshop = new Workshop
                {
                    Name = "Principal",
                    Address = corporation.Address,
                    Active = true,
                    DateCreated = DateTime.UtcNow,
                    CorporationId = corporationId
                };
                _context.Workshops.Add(workshop);
                await _context.SaveChangesAsync();
            }

            Guid? id = workshop.WorkshopId;
            await _context.ProductStorages.Where(x => x.CorporationId == corporationId && x.WorkshopId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.WorkshopId, id));
            await _context.Usuarios.Where(x => x.CorporationId == corporationId && x.WorkshopId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.WorkshopId, id));
            await _context.Technicians.Where(x => x.CorporationId == corporationId && x.WorkshopId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.WorkshopId, id));
            await _context.WorkOrders.Where(x => x.CorporationId == corporationId && x.WorkshopId == null)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.WorkshopId, id));
        }
    }

    //Los productos que colgaban de un servicio pasan a ser lineas de la orden
    private async Task CheckOrderPartsAsync()
    {
        await _context.InventoryMovements
            .Where(x => x.WorkOrderDetailPartId != null && x.WorkOrderDetailId != null)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.WorkOrderDetailId, (Guid?)null));

        await _context.WorkOrderDetailParts
            .Where(x => x.WorkOrderId == null && x.WorkOrderDetailId != null)
            .ExecuteUpdateAsync(set => set
                .SetProperty(x => x.WorkOrderId, x => _context.WorkOrderDetails
                    .Where(detail => detail.WorkOrderDetailId == x.WorkOrderDetailId)
                    .Select(detail => (Guid?)detail.WorkOrderId)
                    .FirstOrDefault())
                .SetProperty(x => x.WorkOrderDetailId, (Guid?)null));
    }

    private void LogDatabaseTarget()
    {
        var connection = _context.Database.GetDbConnection();
        Console.WriteLine($"Seed DB Target: Server={connection.DataSource}; Database={connection.Database}");
    }

    private async Task LogSeedCountsAsync()
    {
        Console.WriteLine(
            $"Seed Counts: Roles={await _context.Roles.CountAsync()}; "
            + $"Users={await _context.Users.CountAsync()}; "
            + $"Countries={await _context.Countries.CountAsync()}; "
            + $"States={await _context.States.CountAsync()}; "
            + $"Cities={await _context.Cities.CountAsync()}; "
            + $"SoftPlans={await _context.SoftPlans.CountAsync()}; "
            + $"Corporations={await _context.Corporations.CountAsync()}");
    }

    private static async Task RunSeedStepAsync(string stepName, Func<Task> seedStep)
    {
        Console.WriteLine($"Seed: {stepName} iniciado");
        try
        {
            await seedStep();
            Console.WriteLine($"Seed: {stepName} OK");
        }
        catch (Exception ex)
        {
            throw new ApplicationException($"Seed fallo en {stepName}: {ex.Message}", ex);
        }
    }

    private async Task CheckSoftPlan()
    {
        if (!_context.SoftPlans.Any())
        {
            //Alimentando Planes
            _context.SoftPlans.Add(new SoftPlan
            {
                Name = "Plan 1 Mes",
                Price = 50,
                Meses = 1,
                ClientsCount = 2,
                Active = true
            });
            _context.SoftPlans.Add(new SoftPlan
            {
                Name = "Plan 6 Mes",
                Price = 300,
                Meses = 6,
                ClientsCount = 10,
                Active = true
            });
            _context.SoftPlans.Add(new SoftPlan
            {
                Name = "Plan 12 Mes",
                Price = 600,
                Meses = 12,
                ClientsCount = 100,
                Active = true
            });
            await _context.SaveChangesAsync();
        }
    }


    //Los planes de la pagina publica. Se crean una sola vez; despues se editan desde Planes
    private async Task CheckPublicPlansAsync()
    {
        if (await _context.SoftPlans.AnyAsync(x => x.ShowOnPage)) return;

        _context.SoftPlans.AddRange(
            new SoftPlan { Name = "Gratis", Price = 0, Meses = 3, WorkshopLimit = 1, VehicleLimit = 50, Active = true, ShowOnPage = true },
            new SoftPlan { Name = "Básico", Price = 20, Meses = 1, WorkshopLimit = 1, VehicleLimit = 300, Active = true, ShowOnPage = true },
            new SoftPlan { Name = "Pro", Price = 40, Meses = 1, WorkshopLimit = 3, VehicleLimit = 1500, Active = true, ShowOnPage = true },
            new SoftPlan { Name = "Empresa", Price = 80, Meses = 1, WorkshopLimit = 10, VehicleLimit = 6000, Active = true, ShowOnPage = true });
        await _context.SaveChangesAsync();
    }

    //Paises para el registro desde la pagina publica
    private async Task CheckLatinCountriesAsync()
    {
        string[] names =
        [
            "Argentina", "Bolivia", "Brasil", "Chile", "Colombia", "Costa Rica", "Cuba", "Ecuador", "El Salvador",
            "Guatemala", "Honduras", "México", "Nicaragua", "Panamá", "Paraguay", "Perú", "Puerto Rico",
            "República Dominicana", "Uruguay", "Venezuela"
        ];

        List<string> saved = await _context.Countries.Select(x => x.Name).ToListAsync();

        _context.Countries.AddRange(names
            .Where(name => !saved.Contains(name, StringComparer.OrdinalIgnoreCase))
            .Select(name => new Country { Name = name }));
        await _context.SaveChangesAsync();
    }

    private async Task CheckCorporationAsync()
    {
        if (!_context.Corporations.Any())
        {
            Country country = await _context.Countries.FirstOrDefaultAsync(x => x.Name == "United States")
                ?? await _context.Countries.FirstAsync();

            SoftPlan softPlan = await _context.SoftPlans.OrderByDescending(x => x.Meses).FirstAsync();

            Corporation corporation = new()
            {
                Name = "Nexxtplanet LLC",
                NroDocument = "3445645645",
                Phone = "786 503 4489",
                Address = "Street 45",
                CountryId = country.CountryId,
                SoftPlanId = softPlan.SoftPlanId,
                DateStart = DateTime.Now,
                DateEnd = DateTime.Now.AddYears(10),
                Active = true
            };
            _context.Corporations.Add(corporation);
            await _context.SaveChangesAsync();
        }
    }

    private async Task CheckRegistersAsync()
    {
        List<int> corporationIds = await _context.Corporations
            .Select(item => item.CorporationId)
            .ToListAsync();

        foreach (int corporationId in corporationIds)
        {
            bool exists = await _context.Registers
                .AnyAsync(item => item.CorporationId == corporationId);

            if (!exists)
            {
                _context.Registers.Add(new Register
                {
                    CorporationId = corporationId
                });
            }
        }

        await _context.SaveChangesAsync();
    }


    private async Task<User> CheckUserAsync(string firstName, string lastName, string username, string email,
    string phone, UserType userType)
    {
        User user = await _userHelper.GetUserByUserNameAsync(username);
        if (user == null)
        {
            user = new()
            {
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                UserName = username,
                PhoneNumber = phone,
                JobPosition = "Administrador",
                UserFrom = "SeedDb",
                UserRoleDetails = new List<UserRoleDetails> { new UserRoleDetails { UserType = userType } },
                Active = true,
            };

            var createResult = await _userHelper.AddUserAsync(user, "hebert1234");
            if (!createResult.Succeeded)
            {
                string errors = string.Join(" | ", createResult.Errors.Select(e => $"{e.Code}: {e.Description}"));
                throw new ApplicationException($"No se pudo crear el usuario seed '{username}': {errors}");
            }

            await _userHelper.AddUserToRoleAsync(user, userType.ToString());

            //Para Confirmar automaticamente el Usuario y activar la cuenta
            string token = await _userHelper.GenerateEmailConfirmationTokenAsync(user);
            var confirmResult = await _userHelper.ConfirmEmailAsync(user, token);
            if (!confirmResult.Succeeded)
            {
                string errors = string.Join(" | ", confirmResult.Errors.Select(e => $"{e.Code}: {e.Description}"));
                throw new ApplicationException($"No se pudo confirmar el email del usuario seed '{username}': {errors}");
            }

            await _userHelper.AddUserClaims(userType, username);
        }
        return user;
    }



    private async Task CheckRolesAsync()
    {
        await _userHelper.CheckRoleAsync(UserType.Admin.ToString());
        await _userHelper.CheckRoleAsync(UserType.Administrator.ToString());
        await _userHelper.CheckRoleAsync(UserType.Auxiliar.ToString());
        await _userHelper.CheckRoleAsync(UserType.Cachier.ToString());
        await _userHelper.CheckRoleAsync(UserType.Collector.ToString());
        await _userHelper.CheckRoleAsync(UserType.Technician.ToString());
        await _userHelper.CheckRoleAsync(UserType.Client.ToString());
    }


    private async Task CheckCountries()
    {
        Response responseCountries = await _apiService.GetListAsync<CountryResponse>("/v1", "/countries");
        if (responseCountries.IsSuccess)
        {
            List<CountryResponse> NlistCountry = (List<CountryResponse>)responseCountries.Result!;
            List<CountryResponse> countries = NlistCountry.Where(x => x.Name == "United States").ToList();

            foreach (CountryResponse item in countries)
            {
                Country? country = await _context.Countries.FirstOrDefaultAsync(c => c.Name == item.Name);
                if (country == null)
                {
                    country = new() { Name = item.Name!, States = new List<State>() };
                    Response responseStates = await _apiService.GetListAsync<StateResponse>("/v1", $"/countries/{item.Iso2}/states");
                    if (responseStates.IsSuccess)
                    {
                        List<StateResponse> states = (List<StateResponse>)responseStates.Result!;
                        foreach (StateResponse stateResponse in states!)
                        {
                            State state = country.States!.FirstOrDefault(s => s.Name == stateResponse.Name!)!;
                            if (state == null)
                            {
                                state = new() { Name = stateResponse.Name!, Cities = new List<City>() };
                                Response responseCities = await _apiService.GetListAsync<CityResponse>("/v1", $"/countries/{item.Iso2}/states/{stateResponse.Iso2}/cities");
                                if (responseCities.IsSuccess)
                                {
                                    List<CityResponse> cities = (List<CityResponse>)responseCities.Result!;
                                    foreach (CityResponse cityResponse in cities)
                                    {
                                        if (cityResponse.Name == "Mosfellsbær" || cityResponse.Name == "Șăulița")
                                        {
                                            continue;
                                        }
                                        City city = state.Cities!.FirstOrDefault(c => c.Name == cityResponse.Name!)!;
                                        if (city == null)
                                        {
                                            state.Cities.Add(new City() { Name = cityResponse.Name! });
                                        }
                                    }
                                }
                                if (state.CitiesNumber > 0)
                                {
                                    country.States.Add(state);
                                }
                            }
                        }
                    }
                    if (country.StatesNumber > 0)
                    {
                        _context.Countries.Add(country);
                        await _context.SaveChangesAsync();
                    }
                }
            }
        }
    }
}
