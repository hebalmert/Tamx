using Tamx.DomainLogic.EntitiesSoftDTO;

namespace Tamx.xFiles.SignatureHelper;

public interface IInventoryVoucherPdfService
{
    byte[] Create(InventoryVoucherPdfDTO model);
}
