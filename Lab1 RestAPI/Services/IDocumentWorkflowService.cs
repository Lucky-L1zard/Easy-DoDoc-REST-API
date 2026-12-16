using Lab1_RestAPI.Models;

namespace Lab1_RestAPI.Services
{
    public interface IDocumentWorkflowService
    {
        Task<Document> CreateDocumentAsync(string title, string content, DateTime createdAt, IEnumerable<Guid> typeIds);
        Task<Document> UpdateDocumentAsync(Guid documentId, string title, string content, DateTime createdAt, IEnumerable<Guid> typeIds);
        Task<Document> SubmitForReviewAsync(Guid documentId);
        Task<DocumentReview> AddReviewAsync(Guid documentId, string reviewerName, ReviewDecision decision, string comment, DateTime? reviewedAt = null);
        Task<Document> ReopenForRevisionAsync(Guid documentId, string reason);
        Task DeleteDocumentSafelyAsync(Guid documentId);
        Task DeleteDocumentTypeSafelyAsync(Guid typeId);
    }
}
