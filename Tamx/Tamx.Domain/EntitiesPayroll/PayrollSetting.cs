using Tamx.Domain.Entities;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayroll;

//Como paga el taller. Uno solo por corporacion
public class PayrollSetting
{
    public Guid PayrollSettingId { get; set; }
    public PayrollFrequency Frequency { get; set; }
    //Solo para el pago semanal: viernes o sabado
    public DayOfWeek PayDay { get; set; }
    public int CorporationId { get; set; }

    public Corporation? Corporation { get; set; }
}
