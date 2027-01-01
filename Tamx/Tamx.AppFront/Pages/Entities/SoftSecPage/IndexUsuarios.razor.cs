using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitesSoftSec;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftSecPage;

public partial class IndexUsuarios
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    private string Filter { get; set; } = string.Empty;

    private int CurrentPage = 1;  //Pagina seleccionada
    private int TotalPages;      //Cantidad total de paginas
    private int TotalRecords;
    private int PageSize = 20;  //Cantidad de registros por pagina

    private const string baseUrl = "api/v1/usuarios";
    public List<Usuario>? Usuarios { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Cargar();
        }
    }


    private string RoleNames(Usuario usuario) =>
        string.Join(", ", (usuario.UsuarioRoles ?? []).Select(role => EnumMultilLanguage.GetLocalizedName(role.UserType)));

    private async Task SelectedPage(int page)
    {
        CurrentPage = page;
        await Cargar(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await Cargar();
    }

    private async Task Cargar(int page = 1)
    {
        var url = $"{baseUrl}?page={page}&recordsnumber={PageSize}";
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            url += $"&filter={Filter}";
        }
        var responseHttp = await _repository.GetAsync<List<Usuario>>(url);
        // Centralizamos el manejo de errores
        bool errorHandled = await _responseHandler.HandleErrorAsync(responseHttp);
        if (errorHandled)
        {
            _navigationManager.NavigateTo("/");
            return;
        }

        Usuarios = responseHttp.Response;
        TotalPages = int.Parse(responseHttp.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.TryParse(responseHttp.HttpResponseMessage.Headers.TryGetValues("Counting", out var counting) ? counting.FirstOrDefault() : null, out int records) ? records : 0;

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component;
        Dictionary<string, object> parameters;
        if (isEdit)
        {
            component = typeof(EditUsuario);
            parameters = new Dictionary<string, object>
            {
                { "Id", id! },
                { "Title", $"{Localizer[nameof(Resource.Edit_Usuario)]}" }
            };
        }
        else
        {
            component = typeof(CreateUsuario);
            parameters = new Dictionary<string, object>
            {
                { "Title", $"{Localizer[nameof(Resource.Create_Usuario)]}" }
            };
        }

        await _modalService.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await Cargar();
                await _sweetAlert.FireAsync(
                    Localizer[isEdit ? nameof(Resource.msg_UpdateSuccessTitle) : nameof(Resource.msg_CreateSuccessTitle)],
                    Localizer[isEdit ? nameof(Resource.msg_UpdateSuccessMessage) : nameof(Resource.msg_CreateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var result = await _sweetAlert.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (result.IsDismissed || result.Value != "true")
            return;

        var responseHttp = await _repository.DeleteAsync($"{baseUrl}/{id}");
        var errorHandler = await _responseHandler.HandleErrorAsync(responseHttp);
        if (errorHandler)
            return;

        await _sweetAlert.FireAsync(Localizer[nameof(Resource.msg_DeleteConfirmationTitle)], Localizer[nameof(Resource.msg_DeleteConfirmationText)], SweetAlertIcon.Success);
        await Cargar();
    }

    private async Task ResendActivationEmailAsync(Guid id)
    {
        var responseHttp = await _repository.PostAsync($"{baseUrl}/{id}/re-email", new { });
        var errorHandler = await _responseHandler.HandleErrorAsync(responseHttp);
        if (errorHandler)
            return;

        await _sweetAlert.FireAsync(Localizer[nameof(Resource.ButtonResendEmail)], Localizer[nameof(Resource.ResendEmail_Success)], SweetAlertIcon.Success);
    }

    //El administrador le apaga la verificacion a quien perdio el telefono
    private async Task ShowModalDosPasosAsync(string userName, string firstName, string lastName)
    {
        var parameters = new Dictionary<string, object>
        {
            { "UserName", userName },
            { "FullName", $"{firstName} {lastName}" }
        };

        await _modalService.ShowAsync(typeof(TwoFactorReset), parameters, async result =>
        {
            if (result.Succeeded)
                await Cargar(CurrentPage);
        });
    }
}
