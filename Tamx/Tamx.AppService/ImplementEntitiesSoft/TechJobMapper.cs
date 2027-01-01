using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EntitiesPortalDTO;

namespace Tamx.AppService.ImplementEntitiesSoft;

// Lo unico que el tecnico necesita de su trabajo: sin costos, precios ni datos privados del cliente.
public static class TechJobMapper
{
    public static TechJobDTO ToDto(WorkOrderDetail detail)
    {
        var order = detail.WorkOrder;

        return new TechJobDTO
        {
            WorkOrderDetailId = detail.WorkOrderDetailId,
            WorkOrderId = detail.WorkOrderId,
            Status = detail.Status,
            Quantity = detail.Quantity,
            Instructions = detail.Instructions,
            ServiceClient = detail.ServiceClient == null ? null : new TechNameDTO { ServiceName = detail.ServiceClient.ServiceName },
            Product = detail.Product == null ? null : new TechNameDTO { Name = detail.Product.Name },
            Technician = detail.Technician == null ? null : new TechPersonDTO
            {
                FirstName = detail.Technician.FirstName,
                LastName = detail.Technician.LastName
            },
            WorkOrder = order == null ? null : new TechJobOrderDTO
            {
                WorkOrderNumber = order.WorkOrderNumber,
                DueDate = order.DueDate,
                VehiclePlate = order.VehiclePlate,
                Client = order.Client == null ? null : new TechPersonDTO
                {
                    FirstName = order.Client.FirstName,
                    LastName = order.Client.LastName,
                    BusinessName = order.Client.BusinessName
                },
                Vehicle = order.Vehicle == null ? null : new TechVehicleDTO
                {
                    Plate = order.Vehicle.Plate,
                    Brand = order.Vehicle.Brand,
                    Model = order.Vehicle.Model
                }
            }
        };
    }
}
