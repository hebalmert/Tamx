using Microsoft.AspNetCore.Mvc.Filters;
using Tamx.AppInfra;

namespace Tamx.AppBack.Helper;

// Solo se guarda el registro que se envia. Cualquier objeto relacionado que venga dentro
// (empresa, cliente, hijos) se descarta para que nadie escriba datos ajenos por esa via.
public class CleanNavigationsFilter : IActionFilter
{
    private readonly DataContext _context;

    public CleanNavigationsFilter(DataContext context)
    {
        _context = context;
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
        foreach (object? model in context.ActionArguments.Values)
        {
            if (model == null) continue;

            var entity = _context.Model.FindEntityType(model.GetType());
            if (entity == null) continue;

            foreach (var navigation in entity.GetNavigations())
            {
                navigation.PropertyInfo?.SetValue(model, null);
            }

            foreach (var navigation in entity.GetSkipNavigations())
            {
                navigation.PropertyInfo?.SetValue(model, null);
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
