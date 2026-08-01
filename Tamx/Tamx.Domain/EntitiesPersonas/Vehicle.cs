using Tamx.Domain.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesPersonas;

public class Vehicle
{
    public Guid VehicleId { get; set; }
    public DateTime DateCreated { get; set; }

    public Guid ClientId { get; set; }

    [Required, MaxLength(20)]
    public string Plate { get; set; } = null!;

    [Required, MaxLength(80)]
    public string Brand { get; set; } = null!;

    [Required, MaxLength(80)]
    public string Model { get; set; } = null!;

    [MaxLength(80)]
    public string? VehicleType { get; set; }

    [Range(1886, 9999)]
    public int? Year { get; set; }

    [MaxLength(50)]
    public string? Color { get; set; }

    [Range(0, int.MaxValue)]
    public int? Mileage { get; set; }

    [MaxLength(17)]
    [RegularExpression("^[A-HJ-NPR-Z0-9]{17}$")]
    public string? Vin { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public bool Active { get; set; }
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public Client? Client { get; set; }

    [NotMapped]
    public string DisplayName => $"{Plate} - {Brand} {Model}".Trim();
}
