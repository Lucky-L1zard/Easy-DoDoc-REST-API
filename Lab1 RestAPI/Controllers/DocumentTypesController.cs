using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Data.DTOs;
using Lab1_RestAPI.Data.Repositories;
using Lab1_RestAPI.Mappings;
using Lab1_RestAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DocumentTypesController : ControllerBase
    {
        private readonly IDocumentTypeRepository _documentTypeRepository;
        private readonly IDocumentWorkflowService _workflowService;
        private readonly DocumentManagementSettings _settings;
        private readonly ILogger<DocumentTypesController> _logger;

        public DocumentTypesController(
            IDocumentTypeRepository documentTypeRepository,
            IDocumentWorkflowService workflowService,
            IOptions<DocumentManagementSettings> settings,
            ILogger<DocumentTypesController> logger)
        {
            _documentTypeRepository = documentTypeRepository;
            _workflowService = workflowService;
            _settings = settings.Value;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DocumentTypeResponseDto>>> GetAllTypes()
        {
            var types = (await _documentTypeRepository.GetAllAsync()).ToList();
            var totalCount = types.Count;

            var limitedTypes = types.Take(_settings.MaxReturnedItems);

            Response.Headers["X-Max-Returned-Items"] = _settings.MaxReturnedItems.ToString();
            if (totalCount > _settings.MaxReturnedItems)
            {
                Response.Headers["X-Total-Count"] = totalCount.ToString();
                _logger.LogWarning(
                    "Список типів документів обрізано з {TotalCount} до {MaxReturnedItems} згідно з конфігурацією.",
                    totalCount,
                    _settings.MaxReturnedItems);
            }

            return Ok(limitedTypes.Select(t => t.ToDto()));
        }

        [HttpGet("paged")]
        public async Task<ActionResult<IEnumerable<DocumentTypeResponseDto>>> GetTypesPaged([FromQuery] int page = 1)
        {
            if (page < 1)
            {
                _logger.LogWarning("Некоректний номер сторінки {Page} при запиті типів документів.", page);
                return BadRequest(new { error = "Номер сторінки (page) повинен бути більшим або рівним 1." });
            }

            var types = (await _documentTypeRepository.GetAllAsync()).ToList();
            var totalCount = types.Count;
            var pageSize = _settings.MaxReturnedItems;
            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

            var pagedTypes = types.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            Response.Headers["X-Max-Returned-Items"] = pageSize.ToString();
            Response.Headers["X-Total-Count"] = totalCount.ToString();
            Response.Headers["X-Page"] = page.ToString();
            Response.Headers["X-Total-Pages"] = totalPages.ToString();

            if (totalCount > pageSize)
            {
                _logger.LogInformation(
                    "Повернуто сторінку {Page} із {TotalPages} для типів документів (розмір сторінки: {PageSize}, всього: {TotalCount}).",
                    page,
                    totalPages,
                    pageSize,
                    totalCount);
            }

            return Ok(pagedTypes.Select(t => t.ToDto()));
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<DocumentTypeResponseDto>> GetTypeById(Guid id)
        {
            var type = await _documentTypeRepository.GetByIdAsync(id);
            if (type == null) return NotFound(new { error = "Тип документа не знайдено." });

            return Ok(type.ToDto());
        }

        [HttpPost]
        public async Task<ActionResult<DocumentTypeResponseDto>> CreateType([FromBody] DocumentTypeCreateDto dto)
        {
            var documentType = dto.ToEntity();
            await _documentTypeRepository.AddAsync(documentType);

            return StatusCode(201, documentType.ToDto());
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateType(Guid id, [FromBody] DocumentTypeCreateDto dto)
        {
            var existingType = await _documentTypeRepository.GetByIdAsync(id);
            if (existingType == null) return NotFound(new { error = "Тип документа не знайдено." });

            existingType.Name = dto.Name;
            existingType.Description = dto.Description;

            await _documentTypeRepository.UpdateAsync(existingType);
            return NoContent();
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteType(Guid id)
        {
            try
            {
                await _workflowService.DeleteDocumentTypeSafelyAsync(id);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("{id:guid}/documents")]
        public async Task<ActionResult<IEnumerable<DocumentResponseDto>>> GetDocumentsByType(Guid id)
        {
            var type = await _documentTypeRepository.GetByIdAsync(id);
            if (type == null) return NotFound(new { error = "Тип документа не знайдено." });

            var docs = await _documentTypeRepository.GetDocumentsByTypeAsync(id);
            return Ok(docs.Select(d => d.ToDto()));
        }
    }
}