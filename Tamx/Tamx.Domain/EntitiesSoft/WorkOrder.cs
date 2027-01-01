using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesGen;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesSoft;

public class WorkOrder
{
    public Guid WorkOrderId { get; set; }
    public int WorkOrderNumber { get; set; }
    public DateTime? DateCreated { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [MaxLength(150)]
    public string? RegisterByName { get; set; }

    public Guid ClientId { get; set; }
    public Guid VehicleId { get; set; }

    //Placa que tenia el vehiculo cuando se hizo la orden (en USA la placa puede cambiar de carro)
    [MaxLength(20)]
    public string? VehiclePlate { get; set; }
    public WorkOrderStatus Status { get; set; } = WorkOrderStatus.Received;
    public WorkOrderPriority Priority { get; set; } = WorkOrderPriority.Normal;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedDate { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    //Como entro el vehiculo: kilometraje y combustible en cuartos (0 = vacio, 4 = lleno)
    [Range(0, int.MaxValue)]
    public int? Mileage { get; set; }

    [Range(0, 4)]
    public int? FuelLevel { get; set; }

    //Golpes y rayones con los que entro
    [MaxLength(500)]
    public string? DamageNotes { get; set; }

    public decimal Total { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }

    public Client? Client { get; set; }
    public Vehicle? Vehicle { get; set; }
    public ICollection<WorkOrderDetail>? Details { get; set; }
    public ICollection<WorkOrderHistory>? History { get; set; }
    public ICollection<WorkOrderDetailPart>? Parts { get; set; }

    // Suma de horas estimadas de los servicios de la orden (tiempo estimado de terminado para el cliente).
    [NotMapped] public int TotalEstimatedHours { get; set; }

    [NotMapped]
    public string VehicleLabel => Vehicle == null
        ? string.Empty
        : $"{VehiclePlate ?? Vehicle.Plate} - {Vehicle.Brand} {Vehicle.Model}".Trim();

    //Horas estimadas escritas a mano; vacio = la suma de los servicios
    public int? EstimatedHours { get; set; }

    //Momento en que se empezo a trabajar: desde ahi ocupa un puesto
    public DateTime? StartedDate { get; set; }

    //Taller al que pertenece
    public Guid? WorkshopId { get; set; }
    public Workshop? Workshop { get; set; }

}
