using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.Entities;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftPlanPage;

public partial class EditPlatformSetting
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    [Parameter] public string? Title { get; set; }

    private const string BaseUrl = "api/v1/platform-settings";

    private PlatformSetting? Setting;
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        var response = await _repository.GetAsync<PlatformSetting>(BaseUrl);
        if (await _responseHandler.HandleErrorAsync(response)) return;

        Setting = response.Response;
    }

    private async Task SaveAsync()
    {
        if (IsSaving) return;

        IsSaving = true;
        try
        {
            var response = await _repository.PutAsync(BaseUrl, Setting);
            if (await _responseHandler.HandleErrorAsync(response)) return;

            await _modalService.CloseAsync(ModalResult.Ok());
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return() => await _modalService.CloseAsync(ModalResult.Cancel());
}
