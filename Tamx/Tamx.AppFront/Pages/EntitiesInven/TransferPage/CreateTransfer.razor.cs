using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.HttpService;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.TransferPage;

public partial class CreateTransfer
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IRepository Repository { get; set; } = null!;
    [Inject] private HttpResponseHandler Responses { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    //Datos de la fila de Inventario; vacios cuando se crea desde la lista
    [Parameter] public Guid CategoryId { get; set; }
    [Parameter] public Guid ProductId { get; set; }
    [Parameter] public Guid StorageId { get; set; }
    [Parameter] public string? ProductName { get; set; }
    [Parameter] public string? StorageName { get; set; }
    [Parameter] public decimal Stock { get; set; }

    private InventoryTransferDTO Model { get; set; } = new();
    private bool IsSaving { get; set; }

    protected override void OnInitialized()
    {
        Model.ProductId = ProductId;
        Model.FromProductStorageId = StorageId;
    }

    private async Task SaveAsync()
    {
        if (IsSaving) return;
        IsSaving = true;

        try
        {
            var response = await Repository.PostAsync<InventoryTransferDTO, Guid>("api/v1/inventory/transfer", Model);
            if (await Responses.HandleErrorAsync(response)) return;
            await Modal.CloseAsync(ModalResult.Ok(response.Response));
        }
        finally
        {
            IsSaving = false;
        }
    }

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
