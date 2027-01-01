using Tamx.Domain.Entities;

namespace Tamx.AppService.InterfacesEntitiesGen;

public interface IWorkshopContext
{
    //Taller sobre el que trabaja el usuario; null solo si la corporacion no tiene ninguno
    Task<Guid?> CurrentIdAsync(User user);

    //Taller del que se puede sacar mercancia; null para el administrador, que puede de cualquiera
    Task<Guid?> LimitIdAsync(User user);
}
