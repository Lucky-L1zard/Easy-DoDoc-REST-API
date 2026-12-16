using Lab1_RestAPI.Models;

namespace Lab1_RestAPI.Data.Repositories
{
    public interface IDocumentTypeRepository : IRepository<DocumentType>
    {
        Task<IEnumerable<Document>> GetDocumentsByTypeAsync(Guid typeId);
        Task<IReadOnlyList<DocumentType>> GetTrackedByIdsAsync(IEnumerable<Guid> typeIds);
        Task<DocumentType?> GetByIdWithDocumentsAndTypesAsync(Guid id);
    }
}