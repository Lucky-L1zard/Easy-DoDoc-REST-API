using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Data.DTOs;
using Lab1_RestAPI.Data.Repositories;
using Lab1_RestAPI.Mappings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IDocumentTypeRepository _documentTypeRepository;
        private readonly DocumentManagementSettings _settings;
        private readonly ILogger<DocumentsController> _logger;

        public DocumentsController(
            IDocumentRepository documentRepository,
            IDocumentTypeRepository documentTypeRepository,
            IOptions<DocumentManagementSettings> settings,
            ILogger<DocumentsController> logger)
        {
            _documentRepository = documentRepository;
            _documentTypeRepository = documentTypeRepository;
            _settings = settings.Value;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DocumentResponseDto>>> GetAllDocuments()
        {
            var docs = (await _documentRepository.GetAllAsync()).ToList();
            var totalCount = docs.Count;

            var limitedDocs = docs.Take(_settings.MaxReturnedItems);

            Response.Headers["X-Max-Returned-Items"] = _settings.MaxReturnedItems.ToString();
            if (totalCount > _settings.MaxReturnedItems)
            {
                Response.Headers["X-Total-Count"] = totalCount.ToString();
                _logger.LogWarning(
                    "Список документів обрізано з {TotalCount} до {MaxReturnedItems} згідно з конфігурацією.",
                    totalCount,
                    _settings.MaxReturnedItems);
            }

            return Ok(limitedDocs.Select(d => d.ToDto()));
        }

        [HttpGet("paged")]
        public async Task<ActionResult<IEnumerable<DocumentResponseDto>>> GetDocumentsPaged([FromQuery] int page = 1)
        {
            if (page < 1)
            {
                _logger.LogWarning("Некоректний номер сторінки {Page} при запиті документів.", page);
                return BadRequest(new { error = "Номер сторінки (page) повинен бути більшим або рівним 1." });
            }

            var docs = (await _documentRepository.GetAllAsync()).ToList();
            var totalCount = docs.Count;
            var pageSize = _settings.MaxReturnedItems;
            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

            var pagedDocs = docs.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            Response.Headers["X-Max-Returned-Items"] = pageSize.ToString();
            Response.Headers["X-Total-Count"] = totalCount.ToString();
            Response.Headers["X-Page"] = page.ToString();
            Response.Headers["X-Total-Pages"] = totalPages.ToString();

            if (totalCount > pageSize)
            {
                _logger.LogInformation(
                    "Повернуто сторінку {Page} із {TotalPages} для документів (розмір сторінки: {PageSize}, всього: {TotalCount}).",
                    page,
                    totalPages,
                    pageSize,
                    totalCount);
            }

            return Ok(pagedDocs.Select(d => d.ToDto()));
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<DocumentResponseDto>> GetDocumentById(Guid id)
        {
            var doc = await _documentRepository.GetByIdAsync(id);
            if (doc == null) return NotFound(new { error = "Документ не знайдено." });

            return Ok(doc.ToDto());
        }

        [HttpPost]
        public async Task<ActionResult<DocumentResponseDto>> CreateDocument([FromBody] DocumentCreateDto dto)
        {
            if (dto.TypeIds.Count > _settings.MaxTypesPerDocument)
            {

                _logger.LogWarning(
                    "Відхилено запит для документа '{Title}': передано {ActualCount} типів при ліміті {MaxTypesPerDocument}.",
                    dto.Title,
                    dto.TypeIds.Count,
                    _settings.MaxTypesPerDocument);

                return BadRequest(new
                {
                    error = $"Перевищено максимально допустиму кількість типів на один документ: {_settings.MaxTypesPerDocument}."
                });
            }
            var distinctTypeIds = dto.TypeIds.Distinct().ToList();
            var selectedTypes = (await _documentTypeRepository.GetTrackedByIdsAsync(distinctTypeIds)).ToList();

            if (selectedTypes.Count != distinctTypeIds.Count)
            {
                var foundIds = selectedTypes.Select(t => t.Id).ToHashSet();
                var missingId = distinctTypeIds.First(id => !foundIds.Contains(id));
                return BadRequest(new { error = $"Тип документа з ID '{missingId}' не знайдено." });
            }

            var document = dto.ToEntity(selectedTypes);

            await _documentRepository.AddAsync(document);
            return StatusCode(201, document.ToDto());
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] DocumentCreateDto dto)
        {
            if (dto.TypeIds.Count > _settings.MaxTypesPerDocument)
            {
                return BadRequest(new
                {
                    error = $"Перевищено максимально допустиму кількість типів на один документ: {_settings.MaxTypesPerDocument}."
                });
            }
            var existingDoc = await _documentRepository.GetByIdAsync(id);
            if (existingDoc == null) return NotFound(new { error = "Документ не знайдено." });

            var distinctTypeIds = dto.TypeIds.Distinct().ToList();
            var selectedTypes = (await _documentTypeRepository.GetTrackedByIdsAsync(distinctTypeIds)).ToList();

            if (selectedTypes.Count != distinctTypeIds.Count)
            {
                var foundIds = selectedTypes.Select(t => t.Id).ToHashSet();
                var missingId = distinctTypeIds.First(id => !foundIds.Contains(id));
                return BadRequest(new { error = $"Тип документа з ID '{missingId}' не знайдено." });
            }

            existingDoc.Title = dto.Title;
            existingDoc.Content = dto.Content;
            existingDoc.CreatedAt = dto.CreatedAt;
            existingDoc.DocumentTypes = selectedTypes;

            await _documentRepository.UpdateAsync(existingDoc);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            var doc = await _documentRepository.GetByIdAsync(id);
            if (doc == null) return NotFound(new { error = "Документ не знайдено." });

            await _documentRepository.DeleteAsync(id);
            return NoContent();
        }

        [HttpGet("{id:guid}/types")]
        public async Task<ActionResult<IEnumerable<DocumentTypeResponseDto>>> GetTypesByDocument(Guid id)
        {
            var doc = await _documentRepository.GetByIdAsync(id);
            if (doc == null) return NotFound(new { error = "Документ не знайдено." });

            var types = await _documentRepository.GetTypesByDocumentAsync(id);
            return Ok(types.Select(t => t.ToDto()));
        }
    }
}