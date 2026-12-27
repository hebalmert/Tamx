using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitesSoftSec;
using Tamx.DomainLogic.EnumTypes;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftSecPage;

public partial class FormUsuario
{
    //Services

    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    //Parameters

    [Parameter, EditorRequired] public Usuario Usuario { get; set; } = null!;
    [Parameter, EditorRequired] public EventCallback OnSubmit { get; set; }
    [Parameter, EditorRequired] public EventCallback ReturnAction { get; set; }
    [Parameter, EditorRequired] public bool IsEditControl { get; set; }
    [Parameter] public bool IsSaving { get; set; }

    //Botones propios de quien abre la ventana, a la izquierda del pie
    [Parameter] public RenderFragment? FooterStart { get; set; }

    private const string BaseUrl = "api/v1/usuarios";

    private string? ImageUrl;
    private int SelectedTab = 1;
    private List<RoleOptionDTO>? RoleOptions;

    //null = todavia no se ha revisado
    private bool? EmailTaken;

    protected override async Task OnInitializedAsync()
    {
        if (IsEditControl)
        {
            ImageUrl = Usuario.ImageFullPath;
        }

        var response = await _repository.GetAsync<List<RoleOptionDTO>>($"{BaseUrl}/rolesList");
        if (await _responseHandler.HandleErrorAsync(response)) return;
        RoleOptions = response.Response;
    }

    private void SelectTab(int tab)
    {
        SelectedTab = tab;
    }

    private void ImageSelected(string imagenBase64)
    {
        Usuario.ImgBase64 = imagenBase64;
        ImageUrl = null;
    }

    private void RoleChanged(int value, ChangeEventArgs args)
    {
        UserType role = (UserType)value;
        Usuario.Roles.Remove(role);
        if (args.Value is true) Usuario.Roles.Add(role);
    }

    private async Task CheckEmailAsync()
    {
        EmailTaken = null;
        if (string.IsNullOrWhiteSpace(Usuario.Email) || !Usuario.Email.Contains('@')) return;

        string query = $"email={Uri.EscapeDataString(Usuario.Email)}";
        if (IsEditControl) query += $"&id={Usuario.UsuarioId}";

        EmailTaken = (await CheckAsync(query))?.EmailTaken;
    }

    private async Task<UserAccountCheckDTO?> CheckAsync(string query)
    {
        var response = await _repository.GetAsync<UserAccountCheckDTO>($"{BaseUrl}/availability?{query}");
        if (await _responseHandler.HandleErrorAsync(response)) return null;

        return response.Response;
    }
}
