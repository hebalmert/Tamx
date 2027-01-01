using CurrieTechnologies.Razor.SweetAlert2;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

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

    private WorkOrder? WorkOrder;
    private WorkOrderBillDTO? Bill;
    //Todas las lineas de la cuenta: servicios y productos
    private List<object> Rows => Bill is null ? [] : [.. Bill.Services, .. Bill.Parts];
    private bool IsClosing;

    private bool CanEditDetails => WorkOrder?.Status is not
        WorkOrderStatus.Done and not
        WorkOrderStatus.Cancelled;

    //Se puede cerrar cuando no queda ningun servicio sin terminar
    private bool CanClose => CanEditDetails && Rows.Count > 0
        && Bill!.Services.All(item => item.Status == WorkOrderDetailStatus.Done);

    private List<WorkOrderEntryPhotoDTO> Photos = [];
    private List<(string? Url, string Caption)>? Gallery;

    private void ShowEntryGallery() => Gallery = Photos
        .Select(photo => ((string?)photo.Url, PhotoCaption(photo)))
        .ToList();

    //Fotos del tecnico: primero las de antes y despues las de despues
    private async Task ShowWorkGalleryAsync(BillServiceDTO service)
    {
        List<(string? Url, string Caption)> pictures = [];

        foreach (var type in new[] { WorkOrderImageType.Before, WorkOrderImageType.After })
        {
            var response = await Repository.GetAsync<List<WorkOrderDetailImage>>($"api/v1/workorderdetailimages/{service.WorkOrderDetailId}/{(int)type}");
            if (await Responses.HandleErrorAsync(response)) return;

            string name = Localizer[type == WorkOrderImageType.Before ? nameof(Resource.Photo_Before) : nameof(Resource.Photo_After)];
            pictures.AddRange((response.Response ?? []).Select(image => (image.ImageFullPath, $"{service.Name} · {name}")));
        }

        Gallery = pictures;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        var orderResponse = await Repository.GetAsync<WorkOrder>(
            $"/api/v1/workorders/{Id}");

        if (await Responses.HandleErrorAsync(orderResponse))
        {
            Navigation.NavigateTo("/workorders");
            return;
        }

        var billResponse = await Repository.GetAsync<WorkOrderBillDTO>(
            $"/api/v1/workorderdetails/{Id}/bill");

        if (await Responses.HandleErrorAsync(billResponse))
        {
            Navigation.NavigateTo("/workorders");
            return;
        }

        var photosResponse = await Repository.GetAsync<List<WorkOrderEntryPhotoDTO>>(
            $"/api/v1/workorderentryphotos/{Id}");

        if (!await Responses.HandleErrorAsync(photosResponse))
        {
            Photos = photosResponse.Response ?? [];
        }

        WorkOrder = orderResponse.Response;
        Bill = billResponse.Response;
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
                { "Title", Localizer[nameof(Resource.WorkOrder_EditService)].Value },
                { "OrderInfo", $"#{WorkOrder!.WorkOrderNumber}" }
            };
        }
        else
        {
            component = typeof(CreateWorkOrderDetail);
            parameters = new Dictionary<string, object>
            {
                { "WorkOrderId", Id },
                { "Title", Localizer[nameof(Resource.WorkOrder_AddService)].Value },
                { "OrderInfo", $"#{WorkOrder!.WorkOrderNumber}" }
            };
        }

        await Modal.ShowAsync(component, parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync();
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
            await LoadAsync();
        }
    }

    private async Task ShowDetailStatusModalAsync(BillServiceDTO detail)
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderDetailId", detail.WorkOrderDetailId },
            { "CurrentStatus", detail.Status },
            { "ServiceName", detail.Name },
            { "OrderInfo", $"#{WorkOrder!.WorkOrderNumber} · {WorkOrder.VehiclePlate ?? WorkOrder.Vehicle?.Plate}" },
            { "TechnicianName", detail.Technician },
            { "Title", Localizer[nameof(Resource.WorkOrder_ChangeStatus)].Value }
        };

        await Modal.ShowAsync<ChangeWorkOrderDetailStatus>(parameters, async result =>
        {
            if (result.Succeeded)
            {
                await LoadAsync();
                await Alerts.FireAsync(
                    Localizer[nameof(Resource.msg_UpdateSuccessTitle)],
                    Localizer[nameof(Resource.msg_UpdateSuccessMessage)],
                    SweetAlertIcon.Success);
            }
        });
    }

    private Task ShowPartsModalAsync()
    {
        var parameters = new Dictionary<string, object>
        {
            { "WorkOrderId", Id },
            { "Title", Localizer[nameof(Resource.Part_Add)].Value },
            { "Subtitle", $"#{WorkOrder!.WorkOrderNumber} · {Bill!.WorkshopName}" }
        };

        return Modal.ShowAsync<WorkOrderDetailParts>(parameters, ReloadAsync);
    }

    private Task ShowEditPartAsync(Guid? partId)
    {
        if (!CanEditDetails || partId is null) return Task.CompletedTask;

        var parameters = new Dictionary<string, object>
        {
            { "Id", partId.Value },
            { "Title", Localizer[nameof(Resource.Part_Edit)].Value }
        };

        return Modal.ShowAsync<EditOrderPart>(parameters, ReloadAsync);
    }

    private async Task ReloadAsync(ModalResult result)
    {
        if (result.Succeeded)
        {
            await LoadAsync();
            await InvokeAsync(StateHasChanged);
        }
    }

    //La diferencia sale o vuelve al inventario
    private async Task ChangeQuantityAsync(Guid partId, int change)
    {
        var response = await Repository.PutAsync($"/api/v1/workorderdetailparts/quantity/{partId}/{change}", new { });

        if (!await Responses.HandleErrorAsync(response))
        {
            await LoadAsync();
        }
    }

    private async Task DeletePartAsync(Guid partId)
    {
        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Part_Remove)].Value,
            Text = Localizer[nameof(Resource.Part_RemoveAsk)].Value,
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.msg_DeleteConfirmButton)],
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (confirm.IsDismissed || confirm.Value != "true")
        {
            return;
        }

        var response = await Repository.DeleteAsync($"/api/v1/workorderdetailparts/{partId}");

        if (!await Responses.HandleErrorAsync(response))
        {
            await LoadAsync();
        }
    }

    private async Task CloseOrderAsync()
    {
        if (IsClosing) return;

        var confirm = await Alerts.FireAsync(new SweetAlertOptions
        {
            Title = Localizer[nameof(Resource.Work_Close)].Value,
            Text = string.Format(Localizer[nameof(Resource.Work_CloseAsk)], Bill!.Total.ToString("N2")),
            Icon = SweetAlertIcon.Question,
            ShowCancelButton = true,
            ConfirmButtonText = Localizer[nameof(Resource.Work_Close)].Value,
            CancelButtonText = Localizer[nameof(Resource.ButtonCancel)]
        });

        if (confirm.IsDismissed || confirm.Value != "true") return;

        IsClosing = true;

        try
        {
            var response = await Repository.PostAsync($"/api/v1/workorders/{Id}/close", new { });
            if (await Responses.HandleErrorAsync(response)) return;

            await LoadAsync();
            await Alerts.FireAsync(string.Empty, Localizer[nameof(Resource.Work_Closed)], SweetAlertIcon.Success);
        }
        finally
        {
            IsClosing = false;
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

    private string VehicleSummary => string.Join(" · ", new[] { WorkOrder?.Vehicle?.Year?.ToString(), WorkOrder?.Vehicle?.Color }
        .Where(part => !string.IsNullOrWhiteSpace(part)));

    private string FuelText => WorkOrder?.FuelLevel switch
    {
        0 => "E",
        1 => "1/4",
        2 => "1/2",
        3 => "3/4",
        4 => "F",
        _ => "-"
    };

    private string PhotoCaption(WorkOrderEntryPhotoDTO photo)
    {
        string name = Localizer[photo.View switch
        {
            EntryPhotoView.Front => nameof(Resource.Photo_Front),
            EntryPhotoView.Rear => nameof(Resource.Photo_Rear),
            EntryPhotoView.Left => nameof(Resource.Photo_Left),
            EntryPhotoView.Right => nameof(Resource.Photo_Right),
            EntryPhotoView.Dashboard => nameof(Resource.Photo_Dashboard),
            EntryPhotoView.Interior => nameof(Resource.Photo_Interior),
            _ => nameof(Resource.Photo_Damage)
        }];

        return $"{name} · {photo.DateCreated?.ToLocalTime():MM/dd/yyyy HH:mm}";
    }

    private string GetClientName()
    {
        return string.IsNullOrWhiteSpace(WorkOrder?.Client?.BusinessName)
            ? $"{WorkOrder?.Client?.FirstName} {WorkOrder?.Client?.LastName}".Trim()
            : WorkOrder.Client.BusinessName;
    }

    private string GetDateCreated()
    {
        return WorkOrder?.DateCreated?.ToLocalTime().ToString("MM/dd/yyyy HH:mm")
            ?? string.Empty;
    }
}
