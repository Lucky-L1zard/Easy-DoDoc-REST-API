using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Data.Repositories
{
    public class DocumentTypeRepository : IDocumentTypeRepository
    {
        internal const string AllTypesCacheKey = "document_types_all";
        internal static string GetTypeByIdCacheKey(Guid id) => $"document_type_{id}";
        internal static string GetDocumentsByTypeCacheKey(Guid typeId) => $"documents_by_type_{typeId}";

        private readonly AppDbContext _context;
        private readonly IMemoryCache _cache;
        private readonly ILogger<DocumentTypeRepository> _logger;
        private readonly DocumentManagementSettings _settings;

        public DocumentTypeRepository(
            AppDbContext context,
            IMemoryCache cache,
            ILogger<DocumentTypeRepository> logger,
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

        public async Task<IEnumerable<DocumentType>> GetAllAsync()
        {
            _logger.LogInformation("Отримання списку всіх типів документів (кешування увімкнено: {EnableCaching}).", _settings.EnableCaching);

            if (_settings.EnableCaching && _cache.TryGetValue(AllTypesCacheKey, out IEnumerable<DocumentType>? cachedTypes) && cachedTypes != null)
            {
                _logger.LogInformation("Список типів документів ({Count} шт.) повернуто з кешу за ключем '{CacheKey}'.", cachedTypes.Count(), AllTypesCacheKey);
                return cachedTypes;
            }

            var types = await _context.DocumentTypes.AsNoTracking().Include(t => t.Documents).ToListAsync();

            _logger.LogInformation("Отримано {Count} типів документів із бази даних.", types.Count);

            if (_settings.EnableCaching)
            {
                _cache.Set(AllTypesCacheKey, types, CreateCacheOptions());
                _logger.LogInformation("Список типів документів збережено в кеш за ключем '{CacheKey}' на {Minutes} хв.",
                    AllTypesCacheKey, _settings.CacheDurationMinutes);
            }

            return types;
        }

        public async Task<DocumentType?> GetByIdAsync(Guid id)
        {
            _logger.LogInformation("Отримання типу документа з ID {TypeId}.", id);

            var cacheKey = GetTypeByIdCacheKey(id);
            if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out DocumentType? cachedType))
            {
                _logger.LogInformation("Тип документа з ID {TypeId} знайдено в кеші за ключем '{CacheKey}'.", id, cacheKey);
                return cachedType;
            }

            var type = await _context.DocumentTypes.AsNoTracking().Include(t => t.Documents).FirstOrDefaultAsync(t => t.Id == id);

            if (type == null)
            {
                _logger.LogWarning("Тип документа з ID {TypeId} не знайдено в базі даних.", id);
                return null;
            }

            _logger.LogInformation("Тип документа з ID {TypeId} знайдено в базі даних.", id);

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, type, CreateCacheOptions());
                _logger.LogInformation("Тип документа з ID {TypeId} збережено в кеш на {Minutes} хв.", id, _settings.CacheDurationMinutes);
            }

            return type;
        }

        public async Task<DocumentType?> GetByIdWithDocumentsAndTypesAsync(Guid id)
        {
            return await _context.DocumentTypes
                .Include(t => t.Documents)
                    .ThenInclude(d => d.DocumentTypes)
                .FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task AddAsync(DocumentType entity)
        {
            _logger.LogInformation("Додавання нового типу документа '{Name}' (ID {TypeId}).", entity.Name, entity.Id);

            await _context.DocumentTypes.AddAsync(entity);
            await _context.SaveChangesAsync();

            InvalidateTypeCache(entity.Id);
            _logger.LogInformation("Тип документа з ID {TypeId} успішно додано та інвалідовано кеш.", entity.Id);
        }

        public async Task UpdateAsync(DocumentType entity)
        {
            _logger.LogInformation("Оновлення типу документа з ID {TypeId}.", entity.Id);

            var trackedType = await _context.DocumentTypes.Include(t => t.Documents).FirstOrDefaultAsync(t => t.Id == entity.Id);

            if (trackedType == null)
            {
                _logger.LogWarning("Спроба оновити неіснуючий тип документа з ID {TypeId}.", entity.Id);
                return;
            }

            var relatedDocIds = trackedType.Documents.Select(d => d.Id).ToList();

            trackedType.Name = entity.Name;
            trackedType.Description = entity.Description;

            await _context.SaveChangesAsync();

            InvalidateTypeCache(entity.Id);

            _cache.Remove(DocumentRepository.AllDocumentsCacheKey);
            foreach (var docId in relatedDocIds)
            {
                _cache.Remove(DocumentRepository.GetDocumentByIdCacheKey(docId));
                _cache.Remove(DocumentRepository.GetTypesByDocumentCacheKey(docId));
            }

            _logger.LogInformation(
                "Тип документа з ID {TypeId} успішно оновлено та інвалідовано кеш (пов'язаних документів: {DocCount}).",
                entity.Id,
                relatedDocIds.Count);
        }

        public async Task DeleteAsync(Guid id)
        {
            _logger.LogInformation("Видалення типу документа з ID {TypeId}.", id);

            var type = await _context.DocumentTypes.Include(t => t.Documents).FirstOrDefaultAsync(t => t.Id == id);

            if (type != null)
            {
                var relatedDocIds = type.Documents.Select(d => d.Id).ToList();

                _context.DocumentTypes.Remove(type);
                await _context.SaveChangesAsync();

                InvalidateTypeCache(id);

                _cache.Remove(DocumentRepository.AllDocumentsCacheKey);
                foreach (var docId in relatedDocIds)
                {
                    _cache.Remove(DocumentRepository.GetDocumentByIdCacheKey(docId));
                    _cache.Remove(DocumentRepository.GetTypesByDocumentCacheKey(docId));
                }

                _logger.LogInformation("Тип документа з ID {TypeId} видалено, кеш оновлено (пов'язаних документів: {DocCount}).",
                    id, relatedDocIds.Count);
            }
            else
            {
                _logger.LogWarning("Спроба видалити неіснуючий тип документа з ID {TypeId}.", id);
            }
        }

        public async Task<IEnumerable<Document>> GetDocumentsByTypeAsync(Guid typeId)
        {
            _logger.LogInformation("Отримання документів для типу з ID {TypeId}.", typeId);

            var cacheKey = GetDocumentsByTypeCacheKey(typeId);
            if (_settings.EnableCaching && _cache.TryGetValue(cacheKey, out IEnumerable<Document>? cachedDocs) && cachedDocs != null)
            {
                _logger.LogInformation("Документи ({Count} шт.) для типу {TypeId} отримано з кешу.", cachedDocs.Count(), typeId);
                return cachedDocs;
            }

            var documentType = await _context.DocumentTypes.AsNoTracking().Include(t => t.Documents).FirstOrDefaultAsync(t => t.Id == typeId);

            var documents = documentType?.Documents?.ToList() ?? new List<Document>();
            _logger.LogInformation("Для типу {TypeId} знайдено {Count} документів у базі даних.", typeId, documents.Count);

            if (_settings.EnableCaching)
            {
                _cache.Set(cacheKey, documents, CreateCacheOptions());
                _logger.LogInformation("Документи для типу {TypeId} збережено в кеш на {Minutes} хв.", typeId, _settings.CacheDurationMinutes);
            }

            return documents;
        }

        public async Task<IReadOnlyList<DocumentType>> GetTrackedByIdsAsync(IEnumerable<Guid> typeIds)
        {
            var distinctIds = typeIds.Distinct().ToList();
            if (distinctIds.Count == 0)
            {
                return Array.Empty<DocumentType>();
            }

            _logger.LogInformation("Отримання {Count} відстежуваних типів документів за ID.", distinctIds.Count);

            return await _context.DocumentTypes.Where(t => distinctIds.Contains(t.Id)).ToListAsync();
        }

        private void InvalidateTypeCache(Guid typeId)
        {
            _cache.Remove(AllTypesCacheKey);
            _cache.Remove(GetTypeByIdCacheKey(typeId));
            _cache.Remove(GetDocumentsByTypeCacheKey(typeId));
        }
    }
}