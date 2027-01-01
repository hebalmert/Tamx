using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Localization;
using System.Linq.Expressions;
using Tamx.AppFront.Helper;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Shared;

public partial class InputUserName
{
    //Services

    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    //Parameters

    [Parameter] public string? Value { get; set; }
    [Parameter] public EventCallback<string> ValueChanged { get; set; }
    [Parameter] public Expression<Func<string?>>? ValueExpression { get; set; }

    //Con estos dos se arma el usuario
    [Parameter] public string? FirstName { get; set; }
    [Parameter] public string? LastName { get; set; }

    //En edicion el usuario de login no se cambia
    [Parameter] public bool ReadOnly { get; set; }

    //El registro publico usa su propia ruta porque todavia no hay sesion
    [Parameter] public string BaseUrl { get; set; } = "api/v1/usernames";

    [Parameter] public string? FieldCss { get; set; }
    //Label va encima de la casilla; Prefix va dentro, pegado a ella
    [Parameter] public RenderFragment? Label { get; set; }
    [Parameter] public RenderFragment? Prefix { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }

    [CascadingParameter] private EditContext? EditContext { get; set; }

    private const int MinLength = 6;

    private bool? IsFree;
    private List<string> Options = [];

    //Para no pedir dos veces la propuesta del mismo nombre
    private string? ProposedFor;

    private string StatusCss => IsFree switch
    {
        true => "is-free",
        false => "is-taken",
        null => string.Empty
    };

    //Al tener nombre y apellido, con la casilla vacia, el usuario se propone solo
    protected override async Task OnParametersSetAsync()
    {
        if (ReadOnly || !string.IsNullOrWhiteSpace(Value)) return;
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName)) return;

        string name = $"{FirstName}|{LastName}";
        if (name == ProposedFor) return;
        ProposedFor = name;

        List<string> free = await GetSuggestionsAsync();
        if (free.Count == 0 || !string.IsNullOrWhiteSpace(Value)) return;

        Options = free.Skip(1).ToList();
        await UseAsync(free[0]);
    }

    //La varita: tres opciones que ya estan verificadas
    private async Task SuggestAsync()
    {
        List<string> free = await GetSuggestionsAsync();

        Options = free
            .Where(option => !string.Equals(option, Value, StringComparison.OrdinalIgnoreCase))
            .Take(3)
            .ToList();
    }

    private async Task TypedAsync(string? value)
    {
        await SetValueAsync(value);
        IsFree = null;
        Options = [];

        if (string.IsNullOrWhiteSpace(value) || value.Length < MinLength) return;

        var response = await _repository.GetAsync<bool>($"{BaseUrl}/check?userName={Uri.EscapeDataString(value)}");
        if (await _responseHandler.HandleErrorAsync(response)) return;

        IsFree = response.Response;
        if (IsFree == false) await SuggestAsync();
    }

    //Una opcion ya verificada pasa a la casilla
    private async Task UseAsync(string option)
    {
        IsFree = true;
        await SetValueAsync(option);
    }

    private async Task SetValueAsync(string? value)
    {
        Value = value;
        await ValueChanged.InvokeAsync(value ?? string.Empty);
        if (ValueExpression is not null) EditContext?.NotifyFieldChanged(FieldIdentifier.Create(ValueExpression));
    }

    private async Task<List<string>> GetSuggestionsAsync()
    {
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName)) return [];

        string url = $"{BaseUrl}/suggest?firstName={Uri.EscapeDataString(FirstName)}&lastName={Uri.EscapeDataString(LastName)}";
        var response = await _repository.GetAsync<List<string>>(url);
        if (await _responseHandler.HandleErrorAsync(response)) return [];

        return response.Response ?? [];
    }
}
