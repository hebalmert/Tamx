using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.InterfaceInven;

public interface IInventoryCommandServiceX
{
    Task<ActionResponse<Guid>> TransferAsync(InventoryTransferDTO model, string username);
    Task<ActionResponse<Guid>> WriteOffAsync(InventoryWriteOffDTO model, string username);
}
