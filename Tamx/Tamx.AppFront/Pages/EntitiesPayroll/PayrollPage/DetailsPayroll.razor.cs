using Tamx.xLanguage.Resources;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.JSInterop;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesPayroll.PayrollPage;

public partial class DetailsPayroll
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    [Parameter] public Guid Id { get; set; }
    [Parameter] public string? Title { get; set; }

    private PayrollViewDTO? Period;
    private bool SendingMail;

    private const string BaseUrl = "/api/v1/payroll";
    private bool isLoading;

    protected override async Task OnInitializedAsync()
    {
        isLoading = true;
        StateHasChanged();

        var responseHttp = await _repository.GetAsync<PayrollViewDTO>($"{BaseUrl}/{Id}");
        isLoading = false;

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            await _modalService.CloseAsync(ModalResult.Cancel());
            return;
        }

        Period = responseHttp.Response;
    }

    private static int Offset => (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

    private async Task PrintAsync(Guid detailId)
    {
        var response = await _repository.GetFileAsync($"{BaseUrl}/details/{detailId}/ticket?offset={Offset}");
        if (await _responseHandler.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "nomina.pdf");
    }

    private async Task EmailAsync(Guid detailId)
    {
        if (SendingMail) return;
        SendingMail = true;

        try
        {
            var response = await _repository.PostAsync($"{BaseUrl}/details/{detailId}/ticket/email?offset={Offset}", new { });
            if (await _responseHandler.HandleErrorAsync(response)) return;

            await _sweetAlert.FireAsync(Localizer[nameof(Resource.Mail_Send)], Localizer[nameof(Resource.Mail_Sent)], SweetAlertIcon.Success);
        }
        finally
        {
            SendingMail = false;
        }
    }

    private async Task Return()
    {
        await _modalService.CloseAsync(ModalResult.Cancel());
    }
}
