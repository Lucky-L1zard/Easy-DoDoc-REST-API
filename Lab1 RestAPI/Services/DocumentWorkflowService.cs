using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Data.Repositories;
using Lab1_RestAPI.Models;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Services
{
    public class DocumentWorkflowService : IDocumentWorkflowService
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IDocumentTypeRepository _documentTypeRepository;
        private readonly DocumentManagementSettings _settings;
        private readonly ILogger<DocumentWorkflowService> _logger;

        public DocumentWorkflowService(
            IDocumentRepository documentRepository,
            IDocumentTypeRepository documentTypeRepository,
            IOptions<DocumentManagementSettings> settings,
            ILogger<DocumentWorkflowService> logger)
        {
            _documentRepository = documentRepository;
            _documentTypeRepository = documentTypeRepository;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<Document> CreateDocumentAsync(string title, string content, DateTime createdAt, IEnumerable<Guid> typeIds)
        {
            ValidateCreatedAtNotInFuture(createdAt);

            var distinctTypeIds = typeIds.Distinct().ToList();
            ValidateTypeCountLimit(distinctTypeIds.Count);

            var trackedTypes = await ResolveExistingTypesAsync(distinctTypeIds);
            var document = new Document(title, content, createdAt, DocumentStatus.Draft)
            {
                DocumentTypes = trackedTypes.ToList()
            };

            await _documentRepository.AddAsync(document);
            _logger.LogInformation("Створено документ {DocumentId} зі статусом Draft.", document.Id);
            return document;
        }

        public async Task<Document> UpdateDocumentAsync(Guid documentId, string title, string content, DateTime createdAt, IEnumerable<Guid> typeIds)
        {
            ValidateCreatedAtNotInFuture(createdAt);

            var existingDoc = await _documentRepository.GetByIdWithDetailsAsync(documentId);
            if (existingDoc == null)
                throw new KeyNotFoundException($"Документ з ID '{documentId}' не знайдено.");

            if (existingDoc.Status == DocumentStatus.Approved)
                throw new InvalidOperationException("Затверджений документ не можна редагувати без повернення на доопрацювання.");

            var distinctTypeIds = typeIds.Distinct().ToList();
            ValidateTypeCountLimit(distinctTypeIds.Count);

            var trackedTypes = await ResolveExistingTypesAsync(distinctTypeIds);

            existingDoc.Title = title;
            existingDoc.Content = content;
            existingDoc.CreatedAt = createdAt;
            existingDoc.DocumentTypes = trackedTypes.ToList();

            await _documentRepository.UpdateAsync(existingDoc);
            return existingDoc;
        }

        public async Task<Document> SubmitForReviewAsync(Guid documentId)
        {
            var document = await _documentRepository.GetByIdWithDetailsAsync(documentId);
            if (document == null)
                throw new KeyNotFoundException($"Документ з ID '{documentId}' не знайдено.");

            if (document.Status != DocumentStatus.Draft && document.Status != DocumentStatus.Rejected)
                throw new InvalidOperationException($"Подати на погодження можна лише документ у статусі Draft або Rejected. Поточний статус: {document.Status}.");

            if (string.IsNullOrWhiteSpace(document.Content) || document.Content.Trim().Length < _settings.MinReviewSubmissionContentLength)
                throw new InvalidOperationException($"Вміст документа має містити щонайменше {_settings.MinReviewSubmissionContentLength} символів для подання на погодження.");

            if (document.DocumentTypes == null || document.DocumentTypes.Count == 0)
                throw new InvalidOperationException("Документ повинен мати прив'язаний щонайменше один тип перед відправкою на погодження.");

            document.Status = DocumentStatus.InReview;
            await _documentRepository.UpdateAsync(document);

            _logger.LogInformation("Документ {DocumentId} переведено у статус InReview.", document.Id);
            return document;
        }

        public async Task<DocumentReview> AddReviewAsync(
            Guid documentId,
            string reviewerName,
            ReviewDecision decision,
            string comment,
            DateTime? reviewedAt = null)
        {
            var document = await _documentRepository.GetByIdWithDetailsAsync(documentId);
            if (document == null)
                throw new KeyNotFoundException($"Документ з ID '{documentId}' не знайдено.");

            if (document.Status != DocumentStatus.InReview)
                throw new InvalidOperationException($"Рецензію можна додати лише до документа в статусі InReview. Поточний статус: {document.Status}.");

            var normalizedComment = comment?.Trim() ?? string.Empty;
            if (decision == ReviewDecision.Rejected && normalizedComment.Length < _settings.MinRejectionCommentLength)
                throw new ArgumentException($"При відхиленні документа коментар має містити щонайменше {_settings.MinRejectionCommentLength} символів.", nameof(comment));

            var effectiveReviewedAt = reviewedAt ?? DateTime.UtcNow;
            if (effectiveReviewedAt < document.CreatedAt)
                throw new ArgumentException("Дата рецензії не може бути ранішою за дату створення документа.", nameof(reviewedAt));

            if (document.Reviews.Count >= _settings.MaxReviewsPerDocument)
            {
                var oldestReview = document.Reviews
                    .OrderBy(r => r.CreatedAt)
                    .ThenBy(r => r.Id)
                    .First();

                document.Reviews.Remove(oldestReview);
                _logger.LogInformation(
                    "Досягнуто ліміт рецензій ({MaxReviews}) для документа {DocumentId}. Видалено найстарішу рецензію {OldReviewId}.",
                    _settings.MaxReviewsPerDocument,
                    document.Id,
                    oldestReview.Id);
            }

            var review = new DocumentReview(
                document.Id,
                reviewerName,
                decision,
                normalizedComment,
                createdAt: effectiveReviewedAt,
                reviewedAt: effectiveReviewedAt);

            document.Reviews.Add(review);
            document.Status = decision == ReviewDecision.Approved
                ? DocumentStatus.Approved
                : DocumentStatus.Rejected;

            await _documentRepository.UpdateAsync(document);
            return review;
        }

        public async Task<Document> ReopenForRevisionAsync(Guid documentId, string reason)
        {
            var document = await _documentRepository.GetByIdWithDetailsAsync(documentId);
            if (document == null)
                throw new KeyNotFoundException($"Документ з ID '{documentId}' не знайдено.");

            if (document.Status == DocumentStatus.Draft)
                throw new InvalidOperationException("Документ уже перебуває у статусі Draft.");

            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
                throw new ArgumentException("Причина повернення на доопрацювання має містити щонайменше 5 символів.", nameof(reason));

            document.Status = DocumentStatus.Draft;
            await _documentRepository.UpdateAsync(document);

            _logger.LogInformation("Документ {DocumentId} повернуто на доопрацювання. Причина: {Reason}.", document.Id, reason.Trim());
            return document;
        }

        public async Task DeleteDocumentSafelyAsync(Guid documentId)
        {
            var document = await _documentRepository.GetByIdWithDetailsAsync(documentId);
            if (document == null)
                throw new KeyNotFoundException($"Документ з ID '{documentId}' не знайдено.");

            if (document.Status == DocumentStatus.Approved)
                throw new InvalidOperationException("Затверджений документ не можна видалити з системи.");

            await _documentRepository.DeleteAsync(documentId);
        }

        public async Task DeleteDocumentTypeSafelyAsync(Guid typeId)
        {
            var type = await _documentTypeRepository.GetByIdWithDocumentsAndTypesAsync(typeId);
            if (type == null)
                throw new KeyNotFoundException($"Тип документа з ID '{typeId}' не знайдено.");

            foreach (var doc in type.Documents)
            {
                if (doc.Status == DocumentStatus.Approved)
                    throw new InvalidOperationException($"Неможливо видалити тип '{type.Name}', оскільки він прив'язаний до затвердженого документа '{doc.Title}'.");

                var isLastTypeForDoc = doc.DocumentTypes.Count <= 1 && doc.DocumentTypes.Any(t => t.Id == typeId);
                if (isLastTypeForDoc)
                    throw new InvalidOperationException($"Неможливо видалити тип '{type.Name}', оскільки він є останнім (єдиним) типом документа '{doc.Title}'.");
            }

            await _documentTypeRepository.DeleteAsync(typeId);
        }

        private static void ValidateCreatedAtNotInFuture(DateTime createdAt)
        {
            if (createdAt > DateTime.Now.AddMinutes(1))
                throw new ArgumentException("Дата створення документа не може бути в майбутньому.", nameof(createdAt));
        }

        private void ValidateTypeCountLimit(int typeCount)
        {
            if (typeCount > _settings.MaxTypesPerDocument)
                throw new InvalidOperationException($"Кількість типів документа ({typeCount}) перевищує ліміт ({_settings.MaxTypesPerDocument}).");
        }

        private async Task<IReadOnlyList<DocumentType>> ResolveExistingTypesAsync(IReadOnlyList<Guid> distinctTypeIds)
        {
            if (distinctTypeIds.Count == 0)
                return Array.Empty<DocumentType>();

            var foundTypes = await _documentTypeRepository.GetTrackedByIdsAsync(distinctTypeIds);
            if (foundTypes.Count != distinctTypeIds.Count)
            {
                var foundIds = foundTypes.Select(t => t.Id).ToHashSet();
                var missingId = distinctTypeIds.First(id => !foundIds.Contains(id));
                throw new KeyNotFoundException($"Тип документа з ID '{missingId}' не знайдено.");
            }

            return foundTypes;
        }
    }
}
