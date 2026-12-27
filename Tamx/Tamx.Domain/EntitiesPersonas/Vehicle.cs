using Tamx.Domain.Entities;
using Tamx.xLanguage.Resources;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesPersonas;

public class Vehicle
{
    public Guid VehicleId { get; set; }
    public DateTime DateCreated { get; set; }

    public Guid ClientId { get; set; }

    [Required(ErrorMessageResourceName = nameof(Resource.Validation_Required), ErrorMessageResourceType = typeof(Resource))]
    [MaxLength(20, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Vehicle_Plate), ResourceType = typeof(Resource))]
    public string Plate { get; set; } = null!;

    [Required(ErrorMessageResourceName = nameof(Resource.Validation_Required), ErrorMessageResourceType = typeof(Resource))]
    [MaxLength(80, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Vehicle_Brand), ResourceType = typeof(Resource))]
    public string Brand { get; set; } = null!;

    [Required(ErrorMessageResourceName = nameof(Resource.Validation_Required), ErrorMessageResourceType = typeof(Resource))]
    [MaxLength(80, ErrorMessageResourceName = nameof(Resource.Validation_MaxLength), ErrorMessageResourceType = typeof(Resource))]
    [Display(Name = nameof(Resource.Model), ResourceType = typeof(Resource))]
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
    [RegularExpression("^[A-HJ-NPR-Za-hj-npr-z0-9]{17}$", ErrorMessageResourceName = nameof(Resource.Vehicle_VinInvalid), ErrorMessageResourceType = typeof(Resource))]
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
