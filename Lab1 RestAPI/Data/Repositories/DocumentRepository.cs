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

        private MemoryCacheEntryOptions CreateCacheOptions()
        {
            return new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_settings.CacheDurationMinutes)
            };
        }

        public async Task<IEnumerable<Document>> GetAllAsync()
        {
            _logger.LogInformation("Отримання списку всіх документів (кешування увімкнено: {EnableCaching}).", _settings.EnableCaching);

            if (_settings.EnableCaching && _cache.TryGetValue(AllDocumentsCacheKey, out IEnumerable<Document>? cachedDocs) && cachedDocs != null)
            {
                _logger.LogInformation("Список документів ({Count} шт.) повернуто з кешу за ключем '{CacheKey}'.", cachedDocs.Count(), AllDocumentsCacheKey);
                return cachedDocs;
            }

            var documents = await _context.Documents.AsNoTracking().Include(d => d.DocumentTypes).ToListAsync();

            _logger.LogInformation("Отримано {Count} документів із бази даних.", documents.Count);

            if (_settings.EnableCaching)
            {
                _cache.Set(AllDocumentsCacheKey, documents, CreateCacheOptions());
                _logger.LogInformation("Список документів збережено в кеш за ключем '{CacheKey}' на {Minutes} хв.",
                    AllDocumentsCacheKey, _settings.CacheDurationMinutes);
            }

            return documents;
        }

        public async Task<Document?> GetByIdAsync(Guid id)
        {
            _logger.LogInformation("Отримання документа з ID {DocumentId}.", id);

            var cacheKey = GetDocumentByIdCacheKey(id);
            if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out Document? cachedDoc))
            {
                _logger.LogInformation("Документ з ID {DocumentId} знайдено в кеші за ключем '{CacheKey}'.", id, cacheKey);
                return cachedDoc;
            }

            var document = await _context.Documents.AsNoTracking().Include(d => d.DocumentTypes).FirstOrDefaultAsync(d => d.Id == id);

            if (document == null)
            {
                _logger.LogWarning("Документ з ID {DocumentId} не знайдено в базі даних.", id);
                return null;
            }

            _logger.LogInformation("Документ з ID {DocumentId} знайдено в базі даних.", id);

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, document, CreateCacheOptions());
                _logger.LogInformation("Документ з ID {DocumentId} збережено в кеш на {Minutes} хв.", id, _settings.CacheDurationMinutes);
            }

            return document;
        }

        public async Task AddAsync(Document entity)
        {
            _logger.LogInformation("Додавання нового документа '{Title}' (ID {DocumentId}) з {TypeCount} типами.",
                entity.Title, entity.Id, entity.DocumentTypes.Count);

            await _context.Documents.AddAsync(entity);
            await _context.SaveChangesAsync();

            InvalidateDocumentCache(entity.Id, entity.DocumentTypes.Select(t => t.Id));
            _logger.LogInformation("Документ з ID {DocumentId} успішно додано та інвалідовано кеш.", entity.Id);
        }

        public async Task UpdateAsync(Document entity)
        {
            _logger.LogInformation("Оновлення документа з ID {DocumentId}.", entity.Id);

            var trackedDocument = await _context.Documents.Include(d => d.DocumentTypes).FirstOrDefaultAsync(d => d.Id == entity.Id);

            if (trackedDocument == null)
            {
                _logger.LogWarning("Спроба оновити неіснуючий документ з ID {DocumentId}.", entity.Id);
                return;
            }

            var previousTypeIds = trackedDocument.DocumentTypes.Select(t => t.Id).ToList();

            trackedDocument.Title = entity.Title;
            trackedDocument.Content = entity.Content;
            trackedDocument.CreatedAt = entity.CreatedAt;

            trackedDocument.DocumentTypes.Clear();
            foreach (var type in entity.DocumentTypes)
            {
                trackedDocument.DocumentTypes.Add(type);
            }

            await _context.SaveChangesAsync();

            var currentTypeIds = trackedDocument.DocumentTypes.Select(t => t.Id);
            InvalidateDocumentCache(entity.Id, currentTypeIds, previousTypeIds);

            _logger.LogInformation("Документ з ID {DocumentId} успішно оновлено та інвалідовано кеш.", entity.Id);
        }

        public async Task DeleteAsync(Guid id)
        {
            _logger.LogInformation("Видалення документа з ID {DocumentId}.", id);

            var document = await _context.Documents.Include(d => d.DocumentTypes).FirstOrDefaultAsync(d => d.Id == id);

            if (document != null)
            {
                var relatedTypeIds = document.DocumentTypes.Select(t => t.Id).ToList();

                _context.Documents.Remove(document);
                await _context.SaveChangesAsync();

                InvalidateDocumentCache(id, relatedTypeIds);
                _logger.LogInformation("Документ з ID {DocumentId} видалено, пов'язаний кеш ({TypeCount} типів) очищено.",
                    id, relatedTypeIds.Count);
            }
            else
            {
                _logger.LogWarning("Спроба видалити неіснуючий документ з ID {DocumentId}.", id);
            }
        }

        public async Task<IEnumerable<DocumentType>> GetTypesByDocumentAsync(Guid documentId)
        {
            _logger.LogInformation("Отримання типів для документа з ID {DocumentId}.", documentId);

            var cacheKey = GetTypesByDocumentCacheKey(documentId);
            if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out IEnumerable<DocumentType>? cachedTypes) && cachedTypes != null)
            {
                _logger.LogInformation("Типи ({Count} шт.) для документа {DocumentId} отримано з кешу.", cachedTypes.Count(), documentId);
                return cachedTypes;
            }

            var document = await _context.Documents.AsNoTracking().Include(d => d.DocumentTypes).FirstOrDefaultAsync(d => d.Id == documentId);

            var types = document?.DocumentTypes?.ToList() ?? new List<DocumentType>();
            _logger.LogInformation("Для документа {DocumentId} знайдено {Count} типів у базі даних.", documentId, types.Count);

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, types, CreateCacheOptions());
                _logger.LogInformation("Типи для документа {DocumentId} збережено в кеш на {Minutes} хв.", documentId, _settings.CacheDurationMinutes);
            }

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
                {
                    allAffectedTypeIds.Add(oldTypeId);
                }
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