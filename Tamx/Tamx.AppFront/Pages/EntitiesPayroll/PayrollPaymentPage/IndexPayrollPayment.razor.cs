using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesPayroll.PayrollPaymentPage;

public partial class IndexPayrollPayment
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private SweetAlertService SweetAlert { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private const string BaseUrl = "api/v1/payrollpayments";
    private const string TicketUrl = "api/v1/payroll/details";
    private const int PageSize = 20;

    //Arranca con el mes actual
    private DateTime From = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private DateTime To = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1).AddDays(-1);
    private Guid? EmployeeId;

    private List<PayrollPaymentDTO>? Payments;
    private PayrollPaymentSummaryDTO? Summary;
    private int CurrentPage = 1;
    private int TotalPages;
    private int TotalRecords;
    private bool Sending;
    private string Progress = "...";

    private static int Offset => (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow).TotalMinutes;

    private static string LocalDay(DateTime utc, string format) => DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToLocalTime().ToString(format);

    private string Query
    {
        get
        {
            string url = $"datestart={From:yyyy-MM-dd}&dateend={To:yyyy-MM-dd}&offset={Offset}";
            return EmployeeId == null ? url : $"{url}&employeeId={EmployeeId}";
        }
    }

    protected override Task OnInitializedAsync() => LoadAsync();

    private Task SelectedPage(int page) => LoadAsync(page);

    private Task SearchAsync() => LoadAsync();

    private Task EmployeeSelected(GuidItemModel item)
    {
        EmployeeId = item.Value;
        return LoadAsync();
    }

    private Task EmployeeCleared()
    {
        EmployeeId = null;
        return LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;

        var response = await Repository.GetAsync<List<PayrollPaymentDTO>>($"{BaseUrl}?page={page}&recordsnumber={PageSize}&{Query}");
        if (await Responses.HandleErrorAsync(response)) return;

        Payments = response.Response;
        TotalPages = Header(response.HttpResponseMessage, "Totalpages");
        TotalRecords = Header(response.HttpResponseMessage, "Counting");

        var summary = await Repository.GetAsync<PayrollPaymentSummaryDTO>($"{BaseUrl}/summary?{Query}");
        if (await Responses.HandleErrorAsync(summary)) return;

        Summary = summary.Response;
        StateHasChanged();
    }

    private static int Header(HttpResponseMessage message, string name)
    {
        return message.Headers.TryGetValues(name, out var values) && int.TryParse(values.FirstOrDefault(), out int number)
            ? number
            : 0;
    }

    private async Task PrintAsync(Guid detailId)
    {
        var response = await Repository.GetFileAsync($"{TicketUrl}/{detailId}/ticket?offset={Offset}");
        if (await Responses.HandleErrorAsync(response)) return;

        await JS.InvokeVoidAsync("abrirPdf", response.Response, "nomina.pdf");
    }

    private async Task EmailAsync(Guid detailId)
    {
        if (Sending) return;
        Sending = true;

        try
        {
            var response = await Repository.PostAsync($"{TicketUrl}/{detailId}/ticket/email?offset={Offset}", new { });
            if (await Responses.HandleErrorAsync(response)) return;

            await LoadAsync(CurrentPage);
            await SweetAlert.FireAsync(Localizer[nameof(Resource.Mail_Send)], Localizer[nameof(Resource.Mail_Sent)], SweetAlertIcon.Success);
        }
        finally
        {
            Sending = false;
        }
    }

    //Uno por uno: si uno falla se sigue con los demas
    private async Task SendPendingAsync()
    {
        if (Sending || Summary is null || Summary.Pending.Count == 0) return;

        var answer = await SweetAlert.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.PayPayment_SendPending)],
            Text = $"{Localizer[nameof(Resource.PayPayment_NotSent)]}: {Summary.Pending.Count}",
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Mail_Send)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });
        if (answer.IsDismissed || answer.Value != "true") return;

        Sending = true;
        int sent = 0;
        int failed = 0;

        try
        {
            foreach (Guid detailId in Summary.Pending.ToList())
            {
                var response = await Repository.PostAsync($"{TicketUrl}/{detailId}/ticket/email?offset={Offset}", new { });

                if (response.Error) failed++;
                else sent++;

                Progress = $"{sent + failed} / {Summary.Pending.Count}";
                StateHasChanged();
            }

            await LoadAsync(CurrentPage);
            await SweetAlert.FireAsync(
                Localizer[nameof(Resource.PayPayment_SendPending)],
                $"{Localizer[nameof(Resource.PayPayment_Sent)]}: {sent} · {Localizer[nameof(Resource.PayPayment_Failed)]}: {failed}",
                failed == 0 ? SweetAlertIcon.Success : SweetAlertIcon.Warning);
        }
        finally
        {
            Sending = false;
        }
    }
}
