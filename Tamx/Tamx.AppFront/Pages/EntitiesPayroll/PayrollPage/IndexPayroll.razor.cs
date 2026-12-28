using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesPayrollDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesPayroll.PayrollPage;

public partial class IndexPayroll
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository _repository { get; set; } = null!;
    [Inject] private NavigationManager _navigationManager { get; set; } = null!;
    [Inject] private ModalService _modalService { get; set; } = null!;
    [Inject] private SweetAlertService _sweetAlert { get; set; } = null!;
    [Inject] private HttpResponseHandler _responseHandler { get; set; } = null!;

    private int CurrentPage = 1;
    private int TotalPages;
    private int PageSize = 20;
    private int TotalRecords;
    private PayrollSummaryDTO? Summary;

    private const string BaseUrl = "api/v1/payroll";

    public List<PayrollListDTO>? Periods { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
            await LoadAsync();
    }

    private async Task SelectedPage(int page)
    {
        CurrentPage = page;
        await LoadAsync(page);
    }

    private async Task LoadAsync(int page = 1)
    {
        var url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}";

        var responseHttp = await _repository.GetAsync<List<PayrollListDTO>>(url);

        if (await _responseHandler.HandleErrorAsync(responseHttp))
        {
            _navigationManager.NavigateTo("/");
            return;
        }

        Periods = responseHttp.Response;
        TotalPages = int.Parse(responseHttp.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);

        TotalRecords = responseHttp.HttpResponseMessage.Headers.TryGetValues("Counting", out var counting)
            && int.TryParse(counting.FirstOrDefault(), out int total)
            ? total
            : Periods?.Count ?? 0;

        var summary = await _repository.GetAsync<PayrollSummaryDTO>($"{BaseUrl}/summary");
        if (await _responseHandler.HandleErrorAsync(summary)) return;
        Summary = summary.Response;

        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowCreateModalAsync()
    {
        var parameters = new Dictionary<string, object>
            {
                { "Title", Localizer[nameof(Resource.Payroll_New)].Value }
            };

        await _modalService.ShowAsync(typeof(CreatePayroll), parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await _sweetAlert.FireAsync(
                    Localizer[nameof(Resource.msg_SuccessTitle)],
                    Localizer[nameof(Resource.msg_SuccessMessage)],
                    SweetAlertIcon.Success
                );
            }
        });
    }

    private async Task ShowSettingsAsync()
    {
        var parameters = new Dictionary<string, object>
        {
            { "Title", Localizer[nameof(Resource.Payroll_Settings)].Value }
        };

        await _modalService.ShowAsync(typeof(PayrollSettings), parameters, async result =>
        {
            if (!result.Succeeded) return;

            await _sweetAlert.FireAsync(
                Localizer[nameof(Resource.msg_SuccessTitle)],
                Localizer[nameof(Resource.msg_SuccessMessage)],
                SweetAlertIcon.Success);
        });
    }

    private async Task ShowDetailsModalAsync(Guid id)
    {
        var parameters = new Dictionary<string, object>
            {
                { "Id", id },
                { "Title", Localizer[nameof(Resource.Payroll_Detail)].Value }
            };

        await _modalService.ShowAsync(typeof(DetailsPayroll), parameters, _ => Task.CompletedTask);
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

        var responseHttp = await _repository.DeleteAsync($"{BaseUrl}/{id}");

        if (await _responseHandler.HandleErrorAsync(responseHttp))
            return;

        await _sweetAlert.FireAsync(
            Localizer[nameof(Resource.msg_DeleteConfirmationTitle)],
            Localizer[nameof(Resource.msg_DeleteConfirmationText)],
            SweetAlertIcon.Success);

        await LoadAsync(CurrentPage);
    }
}
