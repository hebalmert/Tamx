using Tamx.Domain.EntitiesSoft;
using Tamx.DomainLogic.EnumTypes;

namespace Tamx.AppFront.Pages.EntitiesSoft.WorkOrderPage;

//Cada una de las cuatro casillas: dos de antes y dos de despues
public class WorkShot
{
    public WorkOrderImageType Type { get; set; }
    public int Number { get; set; }
    public string Name { get; set; } = null!;
    public WorkOrderDetailImage? Image { get; set; }
}
