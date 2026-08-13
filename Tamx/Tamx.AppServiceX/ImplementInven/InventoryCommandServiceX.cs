using Tamx.AppService.InterfacesInven;
using Tamx.AppServiceX.InterfaceInven;
using Tamx.Domain.EntitiesInvenDTO;
using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppServiceX.ImplementInven;

public class InventoryCommandServiceX : IInventoryCommandServiceX
{
    private readonly IInventoryCommandService _service;

    public InventoryCommandServiceX(IInventoryCommandService service)
    {
        _service = service;
    }

    public Task<ActionResponse<bool>> TransferAsync(InventoryTransferDTO model, string username) => _service.TransferAsync(model, username);
    public Task<ActionResponse<bool>> WriteOffAsync(InventoryWriteOffDTO model, string username) => _service.WriteOffAsync(model, username);
}
