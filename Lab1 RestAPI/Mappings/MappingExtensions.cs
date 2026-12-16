using Lab1_RestAPI.Data.DTOs;
using Lab1_RestAPI.Models;

namespace Lab1_RestAPI.Mappings
{
    public static class MappingExtensions
    {
        public static DocumentResponseDto ToDto(this Document doc)
        {
            if (doc == null) return null!;

            return new DocumentResponseDto
            {
                Id = doc.Id,
                Title = doc.Title,
                Content = doc.Content,
                CreatedAt = doc.CreatedAt,
                Status = doc.Status,
                Types = doc.DocumentTypes?.Select(t => t.ToDto()).ToList() ?? new(),
                Reviews = doc.Reviews?.Select(r => r.ToDto()).ToList() ?? new()
            };
        }

        public static DocumentReviewResponseDto ToDto(this DocumentReview review)
        {
            if (review == null) return null!;

            return new DocumentReviewResponseDto
            {
                Id = review.Id,
                DocumentId = review.DocumentId,
                ReviewerName = review.ReviewerName,
                Decision = review.Decision,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt,
                ReviewedAt = review.ReviewedAt
            };
        }

        public static DocumentTypeResponseDto ToDto(this DocumentType type)
        {
            if (type == null) return null!;

            return new DocumentTypeResponseDto
            {
                Id = type.Id,
                Name = type.Name,
                Description = type.Description
            };
        }

        public static Document ToEntity(this DocumentCreateDto dto, IEnumerable<DocumentType> types)
        {
            return new Document(dto.Title, dto.Content, dto.CreatedAt, DocumentStatus.Draft)
            {
                DocumentTypes = types.ToList()
            };
        }

        public static DocumentType ToEntity(this DocumentTypeCreateDto dto)
        {
            return new DocumentType(dto.Name, dto.Description);
        }
    }
}