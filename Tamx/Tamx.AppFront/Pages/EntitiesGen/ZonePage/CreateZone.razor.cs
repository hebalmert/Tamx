using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesGen;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesGen.ZonePage;

public partial class CreateZone
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    private Zone Zone = new() { Active = true };

    private string BaseUrl = "/api/v1/zones";
    private bool isLoading = false;
    private bool IsSaving = false;

    [Parameter] public string? Title { get; set; }

    private async Task Create()
    {
        if (IsSaving || Zone is null)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync(BaseUrl, Zone);

            if (await _responseHandler.HandleErrorAsync(responseHttp))
            {
                await _modalService.CloseAsync(ModalResult.Cancel());
                return;
            }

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
