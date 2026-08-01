using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.Entities;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.Entities.SoftPlanPage;

public partial class EditSoftPlan
{
    //Services

    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    //Parameters

    [Parameter] public int Id { get; set; }
    [Parameter] public string? Title { get; set; }

    //Local State

    private SoftPlan? _softplan;
    private bool IsSaving;
    private const string BaseUrl = "/api/v1/softplans";
    private const string BaseView = "/softplans";

    protected override async Task OnInitializedAsync()
    {
        var responseHttp = await _repository.GetAsync<SoftPlan>($"{BaseUrl}/{Id}");
        if (await _responseHandler.HandleErrorAsync(responseHttp)) return;

        _softplan = responseHttp.Response;
    }

    private async Task Edit()
    {
        if (IsSaving)
            return;

        IsSaving = true;
        try
        {
            var responseHttp = await _repository.PutAsync($"{BaseUrl}", _softplan);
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
