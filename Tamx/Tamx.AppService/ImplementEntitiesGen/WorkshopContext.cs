using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Tamx.AppInfra;
using Tamx.AppService.InterfacesEntitiesGen;
using Tamx.Domain.Entities;

namespace Tamx.AppService.ImplementEntitiesGen;

public class WorkshopContext : IWorkshopContext
{
    private readonly DataContext _context;
    private readonly IHttpContextAccessor _http;

    public WorkshopContext(
        DataContext context,
        IHttpContextAccessor http)
    {
        _context = context;
        _http = http;
    }

    //El administrador trabaja en el que escogio; los demas, en el que tienen asignado
    public async Task<Guid?> CurrentIdAsync(User user)
    {
        bool isAdministrator = _http.HttpContext?.User.IsInRole("Administrator") == true;

        Guid? id = isAdministrator
            ? user.WorkshopId
            : await AssignedIdAsync(user);

        if (id != null && await _context.Workshops.AnyAsync(x => x.WorkshopId == id && x.CorporationId == user.CorporationId && x.Active))
        {
            return id;
        }

        return await _context.Workshops
            .Where(x => x.CorporationId == user.CorporationId && x.Active)
            .OrderBy(x => x.DateCreated)
            .Select(x => (Guid?)x.WorkshopId)
            .FirstOrDefaultAsync();
    }

    public async Task<Guid?> LimitIdAsync(User user)
    {
        if (_http.HttpContext?.User.IsInRole("Administrator") == true) return null;

        return await CurrentIdAsync(user);
    }

    private async Task<Guid?> AssignedIdAsync(User user)
    {
        Guid? id = await _context.Usuarios
            .Where(x => x.UserName == user.UserName && x.CorporationId == user.CorporationId)
            .Select(x => x.WorkshopId)
            .FirstOrDefaultAsync();

        return id ?? await _context.Technicians
            .Where(x => x.UserName == user.UserName && x.CorporationId == user.CorporationId)
            .Select(x => x.WorkshopId)
            .FirstOrDefaultAsync() ?? user.WorkshopId;
    }
}
