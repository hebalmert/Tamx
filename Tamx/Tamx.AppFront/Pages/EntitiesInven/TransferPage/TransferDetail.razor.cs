using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.TransferPage;

public partial class TransferDetail
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private InventoryVoucher Voucher { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    //La fila ya trae todo: no hace falta volver a consultar
    [Parameter] public InventoryDocumentDTO Document { get; set; } = null!;

    private async Task PrintAsync()
    {
        await Voucher.ShowAsync(Document.InventoryMovementId);
    }

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
