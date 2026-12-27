using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppInfra.UserHelper;
using Tamx.AppService.InterfacesSecure;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.Services.ImplementSecure;

public class UserNameService : IUserNameService
{
    //Los mismos limites de la entidad
    private const int MinLength = 6;
    private const int MaxLength = 24;

    //El propuesto mas tres opciones
    private const int Proposals = 4;

    private readonly DataContext _context;
    private readonly IUserHelper _userHelper;
    private readonly HttpErrorHandler _httpErrorHandler;

    public UserNameService(
        DataContext context,
        IUserHelper userHelper,
        HttpErrorHandler httpErrorHandler)
    {
        _context = context;
        _userHelper = userHelper;
        _httpErrorHandler = httpErrorHandler;
    }

    public async Task<ActionResponse<bool>> IsFreeAsync(string? userName)
    {
        try
        {
            bool free = !string.IsNullOrWhiteSpace(userName) && !await ExistsAsync(userName.Trim());

            return new ActionResponse<bool> { WasSuccess = true, Result = free };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<bool>(ex);
        }
    }

    public async Task<ActionResponse<List<string>>> SuggestAsync(string? firstName, string? lastName)
    {
        try
        {
            List<string> free = [];

            foreach (string candidate in Candidates(Clean(firstName), Clean(lastName)))
            {
                if (!await ExistsAsync(candidate)) free.Add(candidate);
                if (free.Count == Proposals) break;
            }

            return new ActionResponse<List<string>> { WasSuccess = true, Result = free };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<List<string>>(ex);
        }
    }

    //En orden de preferencia: HebertMer, HebertMerc, HebertMerchan, HMerchan, Hebert.Mer y luego con numero
    private static IEnumerable<string> Candidates(string name, string surname)
    {
        if (name.Length == 0 || surname.Length == 0) return [];

        //Nombre + 3 letras del apellido; si no llega al minimo se toman mas y al final numeros
        int letters = Math.Min(3, surname.Length);
        while (name.Length + letters < MinLength && letters < surname.Length) letters++;

        string baseName = Cut(name + surname[..letters], MaxLength - 2);
        while (baseName.Length < MinLength) baseName += (baseName.Length % 10).ToString();

        List<string> list =
        [
            baseName,
            name + surname[..Math.Min(letters + 1, surname.Length)],
            name + surname,
            name[..1] + surname,
            name + "." + surname[..Math.Min(3, surname.Length)]
        ];
        list.AddRange(Enumerable.Range(1, 99).Select(number => baseName + number));

        return list
            .Select(candidate => Cut(candidate, MaxLength))
            .Where(candidate => candidate.Length >= MinLength)
            .Distinct(StringComparer.OrdinalIgnoreCase);
    }

    //Primera palabra, sin tildes ni simbolos, con la inicial en mayuscula
    private static string Clean(string? value)
    {
        string word = value?.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        StringBuilder builder = new();

        foreach (char letter in word.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(letter) == UnicodeCategory.NonSpacingMark) continue;
            if (!char.IsAsciiLetterOrDigit(letter)) continue;

            builder.Append(builder.Length == 0 ? char.ToUpperInvariant(letter) : char.ToLowerInvariant(letter));
        }

        return builder.ToString();
    }

    private static string Cut(string value, int length) => value.Length <= length ? value : value[..length];

    //Identity y las tablas: un inactivo todavia no tiene cuenta, pero ya aparto su nombre
    private async Task<bool> ExistsAsync(string userName)
    {
        return await _userHelper.GetUserByUserNameAsync(userName) != null
            || await _context.Usuarios.AnyAsync(x => x.UserName == userName)
            || await _context.Managers.AnyAsync(x => x.UserName == userName)
            || await _context.Technicians.AnyAsync(x => x.UserName == userName)
            || await _context.Clients.AnyAsync(x => x.UserName == userName);
    }
}
