using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesSoft;
using Tamx.Domain.EntitiesSoftDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

public partial class WorkOrderDetailParts
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    [Parameter] public Guid WorkOrderId { get; set; }
    [Parameter] public string? Title { get; set; }
    [Parameter] public string? Subtitle { get; set; }

    private const string BaseUrl = "api/v1/workorderdetailparts";

    private PartAvailabilityDTO? Availability;
    private WorkOrderDetailPart Model = new() { Quantity = 1 };
    private string ProductName = string.Empty;
    private string? AddedName;
    private int SearchKey;
    private bool IsSaving;

    private PartStorageDTO? SelectedStock => Availability?.Storages.FirstOrDefault(item => item.Value == Model.ProductStorageId);

    //Precio con impuesto del nivel escogido por la cantidad
    private decimal LineTotal => Availability is not null && Model.PriceLevel >= 1 && Model.PriceLevel <= Availability.UnitTotals.Count
        ? decimal.Round(Availability.UnitTotals[Model.PriceLevel - 1] * Model.Quantity, 2)
        : 0;

    private async Task ProductSelectedAsync(GuidItemModel product)
    {
        AddedName = null;
        ProductName = product.Name ?? string.Empty;
        Model.ProductId = product.Value;

        var response = await Repository.GetAsync<PartAvailabilityDTO>($"{BaseUrl}/availability/{WorkOrderId}/{product.Value}");
        if (await Responses.HandleErrorAsync(response)) return;

        Availability = response.Response;
        Model.ProductStorageId = Availability?.Storages.FirstOrDefault()?.Value ?? Guid.Empty;
        Model.PriceLevel = 1;
    }

    private void Clear()
    {
        Availability = null;
        Model = new WorkOrderDetailPart { Quantity = 1 };
    }

    private void StorageChanged(ChangeEventArgs args)
    {
        Model.ProductStorageId = Guid.TryParse(args.Value?.ToString(), out Guid id) ? id : Guid.Empty;
    }

    private void PriceChanged(ChangeEventArgs args)
    {
        Model.PriceLevel = int.TryParse(args.Value?.ToString(), out int level) ? level : 1;
    }

    private async Task AddAsync()
    {
        if (IsSaving) return;
        IsSaving = true;

        try
        {
            Model.WorkOrderId = WorkOrderId;
            var response = await Repository.PostAsync(BaseUrl, Model);
            if (await Responses.HandleErrorAsync(response)) return;

            //Queda lista para buscar el siguiente repuesto
            AddedName = ProductName;
            Clear();
            SearchKey++;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private Task Return() => Modal.CloseAsync(ModalResult.Ok());
}
