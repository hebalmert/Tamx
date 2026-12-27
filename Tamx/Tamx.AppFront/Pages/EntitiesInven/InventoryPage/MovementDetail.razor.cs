using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using Tamx.AppFront.GenericModel;
using Tamx.AppFront.Helper;
using Tamx.AppFront.Helper.EnumMultilLanguage;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.EnumTypes;
using Tamx.xLanguage.Resources;

namespace Tamx.AppFront.Pages.EntitiesInven.InventoryPage;

public partial class MovementDetail
{
    [Inject] private IStringLocalizer<Resource> Localizer { get; set; } = null!;
    [Inject] private IEnumMultilLanguageService Enums { get; set; } = null!;
    [Inject] private ModalService Modal { get; set; } = null!;

    //La fila ya trae todo: no hace falta volver a consultar
    [Parameter] public InventoryMovementDTO Movement { get; set; } = null!;

    private string Icon => Movement.MovementType switch
    {
        InventoryMovementType.Purchase => "fa fa-cart-shopping",
        InventoryMovementType.ManualAdjustment => "fa fa-box-open",
        InventoryMovementType.TransferOut or InventoryMovementType.TransferIn => "fa fa-right-left",
        _ => "fa fa-wrench"
    };

    private async Task Return()
    {
        await Modal.CloseAsync(ModalResult.Cancel());
    }
}
