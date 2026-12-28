using Tamx.DomainLogic.ModelUtility;

namespace Tamx.AppService.InterfacesEmails;

public interface IDocumentMailService
{
    Task<ActionResponse<bool>> SendPdfAsync(int corporationId, string? email, string name, string subject, string message, string fileName, byte[] pdf);
}
