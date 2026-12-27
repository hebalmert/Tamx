using Tamx.Domain.Entities;

namespace Tamx.AppService.InterfacesEntitiesGen;

public interface IWorkshopContext
{
    //Taller sobre el que trabaja el usuario; null solo si la corporacion no tiene ninguno
    Task<Guid?> CurrentIdAsync(User user);
}
