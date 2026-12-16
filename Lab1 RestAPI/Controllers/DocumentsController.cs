using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Data.DTOs;
using Lab1_RestAPI.Data.Repositories;
using Lab1_RestAPI.Mappings;
using Lab1_RestAPI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Lab1_RestAPI.Controllers
{
    public record ReopenDocumentRequest(string Reason);

    [Route("api/[controller]")]
    [ApiController]
    public class DocumentsController : ControllerBase
    {
        private readonly IDocumentRepository _documentRepository;
        private readonly IDocumentWorkflowService _workflowService;
        private readonly DocumentManagementSettings _settings;
        private readonly ILogger<DocumentsController> _logger;

        public DocumentsController(
            IDocumentRepository documentRepository,
            IDocumentWorkflowService workflowService,
            IOptions<DocumentManagementSettings> settings,
            ILogger<DocumentsController> logger)
        {
            _documentRepository = documentRepository;
            _workflowService = workflowService;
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
                _logger.LogWarning("Список документів обрізано з {TotalCount} до {MaxReturnedItems}.", totalCount, _settings.MaxReturnedItems);
            }

            return Ok(limitedDocs.Select(d => d.ToDto()));
        }

        [HttpGet("paged")]
        public async Task<ActionResult<IEnumerable<DocumentResponseDto>>> GetDocumentsPaged([FromQuery] int page = 1)
        {
            if (page < 1)
                return BadRequest(new { error = "Номер сторінки (page) повинен бути більшим або рівним 1." });

            var docs = (await _documentRepository.GetAllAsync()).ToList();
            var totalCount = docs.Count;
            var pageSize = _settings.MaxReturnedItems;
            var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
            var pagedDocs = docs.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            Response.Headers["X-Max-Returned-Items"] = pageSize.ToString();
            Response.Headers["X-Total-Count"] = totalCount.ToString();
            Response.Headers["X-Page"] = page.ToString();
            Response.Headers["X-Total-Pages"] = totalPages.ToString();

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
            try
            {
                var created = await _workflowService.CreateDocumentAsync(dto.Title, dto.Content, dto.CreatedAt, dto.TypeIds);
                return StatusCode(201, created.ToDto());
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateDocument(Guid id, [FromBody] DocumentCreateDto dto)
        {
            try
            {
                await _workflowService.UpdateDocumentAsync(id, dto.Title, dto.Content, dto.CreatedAt, dto.TypeIds);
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
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id:guid}/submit-review")]
        public async Task<ActionResult<DocumentResponseDto>> SubmitForReview(Guid id)
        {
            try
            {
                var doc = await _workflowService.SubmitForReviewAsync(id);
                return Ok(doc.ToDto());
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

        [HttpPost("{id:guid}/reviews")]
        public async Task<ActionResult<DocumentReviewResponseDto>> AddReview(Guid id, [FromBody] DocumentReviewCreateDto dto)
        {
            try
            {
                var review = await _workflowService.AddReviewAsync(id, dto.ReviewerName, dto.Decision, dto.Comment, dto.ReviewedAt);
                return StatusCode(201, review.ToDto());
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id:guid}/reopen")]
        public async Task<ActionResult<DocumentResponseDto>> ReopenForRevision(Guid id, [FromBody] ReopenDocumentRequest request)
        {
            try
            {
                var doc = await _workflowService.ReopenForRevisionAsync(id, request.Reason);
                return Ok(doc.ToDto());
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeleteDocument(Guid id)
        {
            try
            {
                await _workflowService.DeleteDocumentSafelyAsync(id);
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