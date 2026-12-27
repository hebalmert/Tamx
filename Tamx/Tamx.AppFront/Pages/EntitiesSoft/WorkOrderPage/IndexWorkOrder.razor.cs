using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Microsoft.JSInterop;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class IndexWorkOrder
{
    [Inject]
    private IRepository Repository { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private ModalService Modal { get; set; } = null!;

    [Inject]
    private SweetAlertService Alerts { get; set; } = null!;

    [Inject]
    private HttpResponseHandler Responses { get; set; } = null!;

    [Inject]
    private IStringLocalizer<Resource> Localizer { get; set; } = null!;

    [Inject]
    private IEnumMultilLanguageService EnumMultilLanguage { get; set; } = null!;

    [Inject]
    private IJSRuntime JS { get; set; } = null!;

    private const string BaseUrl = "api/v1/workorders";
    private const int PageSize = 15;
    private string Filter = string.Empty;
    private int CurrentPage = 1;
    private int TotalPages;
    private Guid? SigningWorkOrderId;

    public List<WorkOrderListDTO>? WorkOrders { get; set; }
    private int TotalRecords;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private Task SelectedPage(int page)
    {
        return LoadAsync(page);
    }

    private async Task SetFilterValue(string value)
    {
        Filter = value;
        await LoadAsync();
    }

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        string url = $"{BaseUrl}?page={page}&recordsnumber={PageSize}"
            + (string.IsNullOrWhiteSpace(Filter) ? string.Empty : $"&filter={Uri.EscapeDataString(Filter)}");
        var response = await Repository.GetAsync<List<WorkOrderListDTO>>(url);

        if (await Responses.HandleErrorAsync(response))
        {
            Navigation.NavigateTo("/");
            return;
        }

        WorkOrders = response.Response;
        TotalPages = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Totalpages").FirstOrDefault()!);
        TotalRecords = int.Parse(
            response.HttpResponseMessage.Headers.GetValues("Counting").FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowPaymentsAsync(Guid workOrderId, decimal total)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", workOrderId },
            { "Total", total }
        };

        await Modal.ShowAsync(typeof(WorkOrderPayments), parameters, _ => Task.CompletedTask);
    }

    private async Task ShowModalAsync(Guid? id = null, bool isEdit = false)
    {
        Type component;
        Dictionary<string, object> parameters;

        if (isEdit)
        {
            component = typeof(EditWorkOrder);
            parameters = new Dictionary<string, object>
            {
                { "Id", id! },
                { "Title", Localizer["WorkOrder_EditTitle"].Value }
            };
        }
        else
        {
            component = typeof(CreateWorkOrder);
            parameters = new Dictionary<string, object>
            {
                { "Title", Localizer["WorkOrder_CreateTitle"].Value }
            };
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                if (!isEdit && result.EntityId.HasValue)
                {
                    await Alerts.FireAsync(
                        Localizer[nameof(Resource.msg_CreateSuccessTitle)],
                        Localizer[nameof(Resource.msg_CreateSuccessMessage)],
                        SweetAlertIcon.Success);
                    Navigation.NavigateTo($"/workorders/details/{result.EntityId.Value}");
                    return;
                }

                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[isEdit
                        ? nameof(Resource.msg_UpdateSuccessTitle)
                        : nameof(Resource.msg_CreateSuccessTitle)],
                    Localizer[isEdit
                        ? nameof(Resource.msg_UpdateSuccessMessage)
                        : nameof(Resource.msg_CreateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private async Task DeleteAsync(Guid id)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.msg_DeleteTitle)],
            Text = Localizer[nameof(Resource.msg_DeleteMessage)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (confirm.IsDismissed || confirm.Value != "true")
        {
            return;
        }

        var response = await Repository.DeleteAsync($"{BaseUrl}/{id}");

        if (!await Responses.HandleErrorAsync(response))
        {
            await LoadAsync(CurrentPage);
        }
    }

    private void NavigateToDetails(Guid id)
    {
        Navigation.NavigateTo($"/workorders/details/{id}");
    }

    private async Task GenerateAcceptanceAsync(Guid id)
    {
        var confirmation = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Acceptance_Generate)],
            Text = Localizer[nameof(Resource.Acceptance_GenerateText)],
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true
        });

        if (confirmation.IsDismissed || confirmation.Value != "true")
        {
            return;
        }

        var response = await Repository.PostAsync($"{BaseUrl}/{id}/acceptance", new { });

        if (!await Responses.HandleErrorAsync(response))
        {
            await Alerts.FireAsync(Localizer[nameof(Resource.Acceptance_Generate)], Localizer[nameof(Resource.Acceptance_Generated)], SweetAlertIcon.Success);
        }
    }

    private async Task PreviewAcceptanceAsync(Guid id)
    {
        var response = await Repository.GetAsync<string>($"{BaseUrl}/{id}/acceptance/preview");

        if (!await Responses.HandleErrorAsync(response) && !string.IsNullOrWhiteSpace(response.Response))
        {
            Navigation.NavigateTo(response.Response, forceLoad: true);
        }
    }

    private async Task StartSigningAsync(Guid id)
    {
        SigningWorkOrderId = id;
        await InvokeAsync(StateHasChanged);
        await JS.InvokeVoidAsync("spixSignature.init", "tamx-acceptance-signature");
    }

    private Task ClearSignatureAsync()
    {
        return JS.InvokeVoidAsync("spixSignature.clear").AsTask();
    }

    private void CancelSigning()
    {
        SigningWorkOrderId = null;
    }

    private async Task SaveSignatureAsync()
    {
        if (!SigningWorkOrderId.HasValue)
        {
            return;
        }

        string signature = await JS.InvokeAsync<string>("spixSignature.getBase64");
        var response = await Repository.PostAsync("api/v1/workorders/acceptance/sign", new
        {
            WorkOrderId = SigningWorkOrderId.Value,
            SignatureBase64 = signature
        });

        if (!await Responses.HandleErrorAsync(response))
        {
            SigningWorkOrderId = null;
            await Alerts.FireAsync(Localizer[nameof(Resource.Acceptance_Sign)], Localizer[nameof(Resource.Acceptance_Signed)], SweetAlertIcon.Success);
        }
    }

    private string GetStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetPriorityName(WorkOrderPriority priority)
    {
        return EnumMultilLanguage.GetLocalizedName(priority);
    }

    private static bool CanModify(WorkOrderListDTO item)
    {
        return item.Status is not WorkOrderStatus.Done
            and not WorkOrderStatus.Cancelled;
    }
}
