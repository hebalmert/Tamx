using Tamx.AppInfra;
using Tamx.AppInfra.ErrorHandling;
using Tamx.AppService.InterfacesDashboard;
using Tamx.DomainLogic.EntitiesDashboardDTO;
using Tamx.DomainLogic.ModelUtility;
using Microsoft.EntityFrameworkCore;

namespace Tamx.AppService.ImplementDashboard;

public class SaasDashboardService : ISaasDashboardService
{
    private readonly DataContext _context;
    private readonly HttpErrorHandler _httpErrorHandler;

    public SaasDashboardService(DataContext context, HttpErrorHandler httpErrorHandler)
    {
        _context = context;
        _httpErrorHandler = httpErrorHandler;
    }

    public async Task<ActionResponse<SaasDashboardSummaryDto>> GetSummaryAsync()
    {
        try
        {
            var summary = new SaasDashboardSummaryDto
            {
                TotalCorporations = await _context.Corporations
                    .AsNoTracking()
                    .CountAsync(),
                ActiveCorporations = await _context.Corporations
                    .AsNoTracking()
                    .CountAsync(corporation => corporation.Active)
            };

            return new ActionResponse<SaasDashboardSummaryDto>
            {
                WasSuccess = true,
                Result = summary
            };
        }
        catch (Exception ex)
        {
            return await _httpErrorHandler.HandleErrorAsync<SaasDashboardSummaryDto>(ex);
        }
    }
}
