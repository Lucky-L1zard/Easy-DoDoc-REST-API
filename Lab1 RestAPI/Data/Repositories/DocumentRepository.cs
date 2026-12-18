using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Data.Repositories
{
    public class DocumentRepository : IDocumentRepository
    {
        internal const string AllDocumentsCacheKey = "documents_all";
        internal static string GetDocumentByIdCacheKey(Guid id) => $"document_{id}";
        internal static string GetTypesByDocumentCacheKey(Guid documentId) => $"document_types_by_doc_{documentId}";

        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<DocumentRepository> _logger;
        private readonly DocumentManagementSettings _settings;

        public DocumentRepository(
            AppDbContext context,
            IMemoryCache cache,
            ILogger<DocumentRepository> logger,
            IOptions<DocumentManagementSettings> settings)
        {
            _context = context;
            _cache = cache;
            _logger = logger;
            _settings = settings.Value;
        }

        private MemoryCacheEntryOptions CreateCacheOptions() => new()
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_settings.CacheDurationMinutes)
        };

        public async Task<IEnumerable<Document>> GetAllAsync()
        {
            if (_settings.EnableCaching && _cache.TryGetValue(AllDocumentsCacheKey, out IEnumerable<Document>? cachedDocs) && cachedDocs != null)
                return cachedDocs;

            var documents = await _context.Documents
                .AsNoTracking()
                .Include(d => d.DocumentTypes)
                .Include(d => d.Reviews)
                .ToListAsync();

            if (_settings.EnableCaching)
                _cache.Set(AllDocumentsCacheKey, documents, CreateCacheOptions());

            return documents;
        }

        public async Task<Document?> GetByIdAsync(Guid id)
        {
            var cacheKey = GetDocumentByIdCacheKey(id);
            if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out Document? cachedDoc))
                return cachedDoc;

            var document = await _context.Documents
                .AsNoTracking()
                .Include(d => d.DocumentTypes)
                .Include(d => d.Reviews)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (document == null)
                return null;

            if (_settings.EnableCaching)
                _cache.Set(cacheKey, document, CreateCacheOptions());

            return document;
        }

        public async Task<Document?> GetByIdWithDetailsAsync(Guid id)
        {
            return await _context.Documents
                .Include(d => d.DocumentTypes)
                .Include(d => d.Reviews)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task AddAsync(Document entity)
        {
            await _context.Documents.AddAsync(entity);
            await _context.SaveChangesAsync();

            InvalidateDocumentCache(entity.Id, entity.DocumentTypes.Select(t => t.Id));
            _logger.LogInformation("Документ з ID {DocumentId} успішно додано та інвалідовано кеш.", entity.Id);
        }

        public async Task UpdateAsync(Document entity)
        {
            var trackedDocument = await _context.Documents
                .Include(d => d.DocumentTypes)
                .Include(d => d.Reviews)
                .FirstOrDefaultAsync(d => d.Id == entity.Id);

            if (trackedDocument == null)
            {
                _logger.LogWarning("Спроба оновити неіснуючий документ з ID {DocumentId}.", entity.Id);
                return;
            }

            var previousTypeIds = trackedDocument.DocumentTypes.Select(t => t.Id).ToHashSet();
            var incomingTypeIds = entity.DocumentTypes.Select(t => t.Id).ToHashSet();

            if (!ReferenceEquals(trackedDocument, entity) && !previousTypeIds.SetEquals(incomingTypeIds))
            {
                trackedDocument.DocumentTypes.Clear();
                foreach (var typeId in incomingTypeIds)
                {
                    var trackedType = await _context.DocumentTypes.FindAsync(typeId);
                    if (trackedType != null)
                    {
                        trackedDocument.DocumentTypes.Add(trackedType);
                    }
                }
            }

            trackedDocument.Title = entity.Title;
            trackedDocument.Content = entity.Content;
            trackedDocument.CreatedAt = entity.CreatedAt;
            trackedDocument.Status = entity.Status;

            var incomingReviewIds = entity.Reviews.Select(r => r.Id).ToHashSet();
            var reviewsToRemove = trackedDocument.Reviews
                .Where(r => !incomingReviewIds.Contains(r.Id))
                .ToList();

            foreach (var oldReview in reviewsToRemove)
            {
                trackedDocument.Reviews.Remove(oldReview);
                _context.DocumentReviews.Remove(oldReview);
            }

            var dbReviewIds = await _context.DocumentReviews
                .AsNoTracking()
                .Where(r => r.DocumentId == trackedDocument.Id)
                .Select(r => r.Id)
                .ToListAsync();

            var dbReviewIdSet = dbReviewIds.ToHashSet();

            foreach (var review in entity.Reviews)
            {
                if (!dbReviewIdSet.Contains(review.Id))
                {
                    review.DocumentId = trackedDocument.Id;
                    if (!trackedDocument.Reviews.Any(r => r.Id == review.Id))
                    {
                        trackedDocument.Reviews.Add(review);
                    }
                    _context.Entry(review).State = EntityState.Added;
                }
            }

            await _context.SaveChangesAsync();

            var currentTypeIds = trackedDocument.DocumentTypes.Select(t => t.Id);
            InvalidateDocumentCache(entity.Id, currentTypeIds, previousTypeIds);
            _logger.LogInformation("Документ з ID {DocumentId} успішно оновлено та інвалідовано кеш.", entity.Id);
        }

        public async Task DeleteAsync(Guid id)
        {
            var document = await _context.Documents
                .Include(d => d.DocumentTypes)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (document != null)
            {
                var relatedTypeIds = document.DocumentTypes.Select(t => t.Id).ToList();
                _context.Documents.Remove(document);
                await _context.SaveChangesAsync();

                InvalidateDocumentCache(id, relatedTypeIds);
                _logger.LogInformation("Документ з ID {DocumentId} видалено, кеш очищено.", id);
            }
        }

        public async Task<IEnumerable<DocumentType>> GetTypesByDocumentAsync(Guid documentId)
        {
            var cacheKey = GetTypesByDocumentCacheKey(documentId);
            if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out IEnumerable<DocumentType>? cachedTypes) && cachedTypes != null)
                return cachedTypes;

            var document = await _context.Documents
                .AsNoTracking()
                .Include(d => d.DocumentTypes)
                .FirstOrDefaultAsync(d => d.Id == documentId);

            var types = document?.DocumentTypes?.ToList() ?? new List<DocumentType>();
            if (_settings.EnableCaching)
                _cache.Set(cacheKey, types, CreateCacheOptions());

            return types;
        }

        private void InvalidateDocumentCache(
            Guid documentId,
            IEnumerable<Guid> relatedTypeIds,
            IEnumerable<Guid>? previousTypeIds = null)
        {
            _cache.Remove(AllDocumentsCacheKey);
            _cache.Remove(GetDocumentByIdCacheKey(documentId));
            _cache.Remove(GetTypesByDocumentCacheKey(documentId));

            var allAffectedTypeIds = relatedTypeIds.ToHashSet();
            if (previousTypeIds != null)
            {
                foreach (var oldTypeId in previousTypeIds)
                    allAffectedTypeIds.Add(oldTypeId);
            }

            foreach (var typeId in allAffectedTypeIds)
            {
                _cache.Remove(DocumentTypeRepository.GetDocumentsByTypeCacheKey(typeId));
                _cache.Remove(DocumentTypeRepository.GetTypeByIdCacheKey(typeId));
            }

            _cache.Remove(DocumentTypeRepository.AllTypesCacheKey);
        }
    }
}