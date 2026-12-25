using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesDent;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

public partial class DetailsWorkOrder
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

    [Parameter]
    public Guid Id { get; set; }

    private const int PageSize = 15;
    private WorkOrder? WorkOrder;
    private List<WorkOrderDetail>? Details;
    private int CurrentPage = 1;
    private int TotalPages;
    private bool IsReceiving;

    private bool CanEditDetails => WorkOrder?.Status is not
        WorkOrderStatus.Done and not
        WorkOrderStatus.Cancelled;

    private bool CanChangeStatus => WorkOrder?.Status is
        WorkOrderStatus.Received or
        WorkOrderStatus.Received or
        WorkOrderStatus.InProgress or
        WorkOrderStatus.Done or
        WorkOrderStatus.InProgress;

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

    private async Task LoadAsync(int page = 1)
    {
        CurrentPage = page;
        var orderResponse = await Repository.GetAsync<WorkOrder>(
            $"/api/v1/workorders/{Id}");

        if (await Responses.HandleErrorAsync(orderResponse))
        {
            Navigation.NavigateTo("/workorders");
            return;
        }

        var detailsResponse = await Repository.GetAsync<List<WorkOrderDetail>>(
            $"/api/v1/workorderdetails?workOrderId={Id}"
            + $"&page={page}&recordsnumber={PageSize}");

        if (await Responses.HandleErrorAsync(detailsResponse))
        {
            Navigation.NavigateTo("/workorders");
            return;
        }

        WorkOrder = orderResponse.Response;
        Details = detailsResponse.Response;
        TotalPages = int.Parse(
            detailsResponse.HttpResponseMessage.Headers
                .GetValues("Totalpages")
                .FirstOrDefault()!);
        await InvokeAsync(StateHasChanged);
    }

    private async Task ShowDetailModalAsync(
        Guid? id = null,
        bool isEdit = false)
    {
        Type component;
        Dictionary<string, object> parameters;

        if (isEdit)
        {
            component = typeof(EditWorkOrderDetail);
            parameters = new Dictionary<string, object>
            {
                { "Id", id! },
                { "Title", Localizer[nameof(Resource.WorkOrder_EditService)].Value }
            };
        }
        else
        {
            component = typeof(CreateWorkOrderDetail);
            parameters = new Dictionary<string, object>
            {
                { "WorkOrderId", Id },
                { "Title", Localizer[nameof(Resource.WorkOrder_AddService)].Value }
            };
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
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

    private async Task DeleteDetailAsync(Guid id)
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

        var response = await Repository.DeleteAsync(
            $"/api/v1/workorderdetails/{id}");

        if (!await Responses.HandleErrorAsync(response))
        {
            await LoadAsync(CurrentPage);
        }
    }

    private async Task ShowStatusModalAsync()
    {
        if (WorkOrder == null)
        {
            return;
        }

        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", WorkOrder.WorkOrderId },
            { "CurrentStatus", WorkOrder.Status },
            { "Title", Localizer[nameof(Resource.WorkOrder_ChangeStatus)].Value }
        };

        await Modal.ShowAsync<ChangeWorkOrderStatus>(parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.msg_UpdateSuccessTitle)],
                    Localizer[nameof(Resource.msg_UpdateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private async Task ShowDetailStatusModalAsync(WorkOrderDetail detail)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", detail.WorkOrderDetailId },
            { "CurrentStatus", detail.Status },
            { "Title", Localizer[nameof(Resource.WorkOrder_ChangeStatus)].Value }
        };

        await Modal.ShowAsync<ChangeWorkOrderDetailStatus>(parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.msg_UpdateSuccessTitle)],
                    Localizer[nameof(Resource.msg_UpdateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private Task ShowWorkOrderHistoryAsync()
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", Id },
            { "Title", Localizer[nameof(Resource.WorkOrder_History)].Value }
        };

        return Modal.ShowAsync<WorkOrderHistoryViewer>(parameters);
    }

    private Task ShowDetailHistoryAsync(Guid id)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", id },
            { "Title", Localizer[nameof(Resource.WorkOrderDetail_History)].Value }
        };

        return Modal.ShowAsync<WorkOrderHistoryViewer>(parameters);
    }

    private Task ShowPartsModalAsync(Guid id)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", id },
            { "Title", "Repuestos" }
        };

        return Modal.ShowAsync<WorkOrderDetailParts>(parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync(CurrentPage);
            }
        });
    }

    private async Task ReceiveAsync()
    {
        if (IsReceiving)
        {
            return;
        }

        IsReceiving = true;

        try
        {
            var response = await Repository.PostAsync(
                $"/api/v1/workorders/{Id}/receive",
                new { });

            if (!await Responses.HandleErrorAsync(response))
            {
                await LoadAsync(CurrentPage);
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.msg_UpdateSuccessTitle)],
                    Localizer[nameof(Resource.WorkOrder_ReceivedSuccess)],
                    SweetAlertIcon.Success);
            }
        }
        finally
        {
            IsReceiving = false;
        }
    }

    private void Return()
    {
        Navigation.NavigateTo("/workorders");
    }

    private string GetStatusName(WorkOrderStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private string GetPriorityName(WorkOrderPriority priority)
    {
        return EnumMultilLanguage.GetLocalizedName(priority);
    }

    private string GetDetailStatusName(WorkOrderDetailStatus status)
    {
        return EnumMultilLanguage.GetLocalizedName(status);
    }

    private static string GetWorkOrderStatusCssClass(WorkOrderStatus status)
    {
        return status switch
        {
            WorkOrderStatus.Draft => "badge bg-secondary fs-6 border-0",
            WorkOrderStatus.Received => "badge bg-warning text-dark fs-6 border-0",
            WorkOrderStatus.Testing => "badge bg-info text-dark fs-6 border-0",
            WorkOrderStatus.InProgress => "badge bg-primary fs-6 border-0",
            WorkOrderStatus.Done => "badge bg-success fs-6 border-0",
            WorkOrderStatus.Cancelled => "badge bg-dark fs-6 border-0",
            _ => "badge bg-secondary fs-6 border-0"
        };
    }

    private static string GetDetailStatusCssClass(WorkOrderDetailStatus status)
    {
        return status switch
        {
            WorkOrderDetailStatus.Pending => "badge bg-warning text-dark border-0",
            WorkOrderDetailStatus.InProgress => "badge bg-primary border-0",
            WorkOrderDetailStatus.Testing => "badge bg-info text-dark border-0",
            WorkOrderDetailStatus.Done => "badge bg-success border-0",
            _ => "badge bg-secondary border-0"
        };
    }

    private string GetClientName()
    {
        return string.IsNullOrWhiteSpace(WorkOrder?.Client?.BusinessName)
            ? $"{WorkOrder?.Client?.FirstName} {WorkOrder?.Client?.LastName}".Trim()
            : WorkOrder.Client.BusinessName;
    }

    private string GetVehicleName()
    {
        return WorkOrder?.Vehicle?.DisplayName ?? string.Empty;
    }

    private static string GetTechnicianName(WorkOrderDetail detail)
    {
        return $"{detail.Technician?.FirstName} {detail.Technician?.LastName}".Trim();
    }

    private string GetDateCreated()
    {
        return WorkOrder?.DateCreated?.ToLocalTime().ToString("MM/dd/yyyy HH:mm")
            ?? string.Empty;
    }

    private static decimal GetDetailTotal(WorkOrderDetail detail)
    {
        return decimal.Round(
            detail.Quantity
            * detail.UnitPrice
            * (1 + detail.TaxRate / 100)
            + (detail.Parts?.Sum(item => item.Quantity * item.UnitPrice * (1 + item.TaxRate / 100))
                ?? (detail.ProductId.HasValue
                    ? detail.ProductQuantity * detail.ProductUnitPrice * (1 + detail.ProductTaxRate / 100)
                    : 0)),
            2);
    }
}
