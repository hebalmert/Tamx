using Tamx.DomainLogic.EnumTypes;

namespace Tamx.Domain.EntitiesPayrollDTO;

public class PayrollGenerateDTO
{
    //Cualquier dia del periodo: las fechas las calcula el sistema
    public DateTime Date { get; set; }

    public PaymentMethod PaymentMethod { get; set; }
}
