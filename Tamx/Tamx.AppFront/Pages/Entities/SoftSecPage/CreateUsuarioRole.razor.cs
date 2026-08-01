using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitesSoftSec;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftSecPage;

public partial class CreateUsuarioRole
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    //Parameters

    [Parameter] public Guid Id { get; set; }  //UsuarioId
    [Parameter] public string? Title { get; set; }

    private UsuarioRole UsuarioRole = new();
    private bool isLoading = false;
    private bool IsSaving = false;
    private string BaseUrl = "/api/v1/usuarioRoles";
    private string BaseView = "/usuarios/detailusuario";

    private async Task Create()
    {
        if (IsSaving)
            return;

        IsSaving = true;
        try
        {
            UsuarioRole.UsuarioId = Id;
            var responseHttp = await _repository.PostAsync($"{BaseUrl}", UsuarioRole);
            if (await _responseHandler.HandleErrorAsync(responseHttp))
                return;

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await _modalService.CloseAsync(ModalResult.Cancel());
    }
}
