using Tamx.Domain.EntitiesGen;
using Tamx.DomainLogic.ItemsGeneric;
using Tamx.DomainLogic.ModelUtility;
using Tamx.DomainLogic.Pagination;
namespace Tamx.AppServiceX.InterfaceEntitiesGen;

public interface IDocumentTypeServiceX
{
    Task<ActionResponse<IEnumerable<GuidItemModel>>> ComboAsync(string username);
    Task<ActionResponse<IEnumerable<DocumentType>>> GetAsync(PaginationDTO pagination, string username);
    Task<ActionResponse<DocumentType>> GetAsync(Guid id, string username);
    Task<ActionResponse<DocumentType>> AddAsync(DocumentType model, string username);
    Task<ActionResponse<DocumentType>> UpdateAsync(DocumentType model, string username);
    Task<ActionResponse<bool>> DeleteAsync(Guid id, string username);
}
