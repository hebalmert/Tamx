using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPersonas;
using Tamx.DomainLogic.EnumTypes;
using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.EntitiesTechnical;

/// <summary>
/// Configuración única de la forma de pago vigente para un técnico.
/// </summary>
public class TecPaymentConfig
{
    public Guid TecPaymentConfigId { get; set; }
    public Guid TechnicianId { get; set; }
    public Technician? Technician { get; set; }

    public TecPaymentMethod PaymentMethod { get; set; }

    [Range(0, 999999999999.99)]
    public decimal PaymentValue { get; set; }

    public bool Active { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? LastModifiedDate { get; set; }

    [MaxLength(450)]
    public string? LastModifiedByUserId { get; set; }

    [MaxLength(150)]
    public string? LastModifiedByName { get; set; }

    public int CorporationId { get; set; }
    public Corporation? Corporation { get; set; }
}
