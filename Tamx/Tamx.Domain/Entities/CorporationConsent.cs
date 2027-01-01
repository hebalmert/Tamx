using System.ComponentModel.DataAnnotations;

namespace Tamx.Domain.Entities;

//La constancia de lo que se acepto al abrir la cuenta
public class CorporationConsent
{
    [Key]
    public Guid CorporationConsentId { get; set; }

    public int CorporationId { get; set; }

    [MaxLength(10)]
    public string Version { get; set; } = null!;

    public string AcceptedText { get; set; } = null!;

    public DateTime AcceptedAtUtc { get; set; }

    public string? UserId { get; set; }

    [MaxLength(150)]
    public string AcceptedByName { get; set; } = null!;

    [MaxLength(256)]
    public string AcceptedByEmail { get; set; } = null!;

    [MaxLength(64)]
    public string? SourceIp { get; set; }

    [MaxLength(512)]
    public string? UserAgent { get; set; }

    public Corporation? Corporation { get; set; }
}
