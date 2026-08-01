using Tamx.Domain.Entities;

namespace Tamx.AppService.InterfaceSchedule;

public interface IScheduleSyncService
{
    Task SyncWorkOrderAsync(Guid workOrderId, User user);
    Task SyncWorkOrderDetailsAsync(Guid workOrderId, User user);
    Task SyncWorkOrderDetailAsync(Guid workOrderDetailId, User user);
}
