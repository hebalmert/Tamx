using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesDent;
using Tamx.Domain.EntitiesDentDTO;
using Tamx.HttpService;
using Microsoft.AspNetCore.Components;

namespace Tamx.AppFront.Pages.EntitiesDent.WorkOrderPage;

public partial class WorkOrderDetailParts
{
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid WorkOrderDetailId { get; set; }
    [Parameter] public string? Title { get; set; }

    private List<WorkOrderDetailPart>? Parts;
    private WorkOrderDetailFormDataDTO? FormData;
    private WorkOrderDetailPart Model = new() { Quantity = 1 };
    private bool IsSaving;

    protected override async Task OnInitializedAsync()
    {
        Model.WorkOrderDetailId = WorkOrderDetailId;
        await LoadAsync();
        var formResponse = await Repository.GetAsync<WorkOrderDetailFormDataDTO>("/api/v1/workorderdetails/form-data");
        if (!await Responses.HandleErrorAsync(formResponse))
        {
            FormData = formResponse.Response;
            if (FormData != null)
            {
                Model.ProductId = FormData.Products.FirstOrDefault()?.ProductId ?? Guid.Empty;
                Model.ProductStorageId = FormData.ProductStorages.FirstOrDefault()?.ProductStorageId ?? Guid.Empty;
            }
        }
    }

    private async Task LoadAsync()
    {
        var response = await Repository.GetAsync<List<WorkOrderDetailPart>>($"/api/v1/workorderdetailparts/{WorkOrderDetailId}");
        if (!await Responses.HandleErrorAsync(response))
        {
            Parts = response.Response ?? [];
        }
    }

    private void ProductChanged(ChangeEventArgs eventArgs)
    {
        Model.ProductId = Guid.TryParse(eventArgs.Value?.ToString(), out Guid id) ? id : Guid.Empty;
    }

    private void StorageChanged(ChangeEventArgs eventArgs)
    {
        Model.ProductStorageId = Guid.TryParse(eventArgs.Value?.ToString(), out Guid id) ? id : Guid.Empty;
    }

    private async Task AddAsync()
    {
        if (IsSaving) return;
        IsSaving = true;
        try
        {
            var response = await Repository.PostAsync("/api/v1/workorderdetailparts", Model);
            if (!await Responses.HandleErrorAsync(response))
            {
                Model = new WorkOrderDetailPart
                {
                    WorkOrderDetailId = WorkOrderDetailId,
                    ProductId = FormData?.Products.FirstOrDefault()?.ProductId ?? Guid.Empty,
                    ProductStorageId = FormData?.ProductStorages.FirstOrDefault()?.ProductStorageId ?? Guid.Empty,
                    Quantity = 1
                };
                await LoadAsync();
            }
        }
        finally { IsSaving = false; }
    }

    private async Task DeleteAsync(Guid id)
    {
        var response = await Repository.DeleteAsync($"/api/v1/workorderdetailparts/{id}");
        if (!await Responses.HandleErrorAsync(response)) await LoadAsync();
    }

    private Task Return() => Modal.CloseAsync(ModalResult.Ok());
    private static decimal GetTotal(WorkOrderDetailPart part) => decimal.Round(part.Quantity * part.UnitPrice * (1 + part.TaxRate / 100), 2);
}
