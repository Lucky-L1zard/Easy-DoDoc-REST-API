using Lab1_RestAPI.Models;

namespace Lab1_RestAPI.Data.Repositories
{
    public interface IDocumentRepository : IRepository<Document>
    {
        Task<IEnumerable<DocumentType>> GetTypesByDocumentAsync(Guid documentId);
        Task<Document?> GetByIdWithDetailsAsync(Guid id);
    }
}