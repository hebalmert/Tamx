using Tamx.Domain.Entities;
using Tamx.Domain.EntitiesPersonas;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Tamx.Domain.EntitiesPayroll;

public class Employee
{
    public Guid EmployeeId { get; set; }
    public DateTime DateCreated { get; set; }

    [Required, MaxLength(50)]
    public string FirstName { get; set; } = null!;

    [Required, MaxLength(50)]
    public string LastName { get; set; } = null!;

    [Required, MaxLength(25)]
    public string Document { get; set; } = null!;

    [MaxLength(50)]
    public string? Position { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal MonthlySalary { get; set; }

    public bool Active { get; set; }

    // Vinculo opcional con un tecnico a sueldo: cuando un TecPaymentConfig usa
    // MonthlySalary se sincroniza este Employee para que la nomina lo pague.
    public Guid? TechnicianId { get; set; }

    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
    public Technician? Technician { get; set; }
}
