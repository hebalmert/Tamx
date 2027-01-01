using Tamx.Domain.EntitiesInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;

namespace Tamx.AppServiceX.InterfaceInven;

public interface IInventoryQueryServiceX
{
    Task<ActionResponse<IEnumerable<ProductStockDTO>>> GetStocksAsync(InventoryFilterDTO pagination, string username);
    Task<ActionResponse<IEnumerable<InventoryMovementDTO>>> GetMovementsAsync(InventoryFilterDTO pagination, string username);
    Task<ActionResponse<InventorySummaryDTO>> GetSummaryAsync(InventoryFilterDTO filter, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> StoragesComboAsync(string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> TargetStoragesComboAsync(Guid sourceId, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> RemovalStoragesComboAsync(string username);
    Task<ActionResponse<byte[]>> GetVoucherAsync(Guid movementId, int offsetMinutes, string username);
    Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetTransfersAsync(InventoryFilterDTO pagination, string username);
    Task<ActionResponse<IEnumerable<InventoryDocumentDTO>>> GetRemovalsAsync(InventoryFilterDTO pagination, string username);
    Task<ActionResponse<IEnumerable<GuidItemModel>>> StockProductsComboAsync(Guid storageId, string? filter, string username);
    ActionResponse<IEnumerable<IntItemModel>> MovementTypesCombo();
}
