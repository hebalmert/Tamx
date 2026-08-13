using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayroll.PayrollPage;

public partial class CreatePayroll
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;

    private PayrollGenerateDTO Model = new() { StartDate = DateTime.Today, EndDate = DateTime.Today };

    private string BaseUrl = "/api/v1/payroll/generate";
    private bool IsSaving = false;

    [Parameter] public string? Title { get; set; }

    private async Task Generate()
    {
        if (IsSaving)
        {
            return;
        }

        IsSaving = true;

        try
        {
            var responseHttp = await _repository.PostAsync(BaseUrl, Model);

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
