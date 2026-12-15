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
                Types = doc.DocumentTypes?.Select(t => t.ToDto()).ToList() ?? new()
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
            var document = new Document(dto.Title, dto.Content, dto.CreatedAt)
            {
                DocumentTypes = types.ToList()
            };
            return document;
        }

        public static DocumentType ToEntity(this DocumentTypeCreateDto dto)
        {
            return new DocumentType(dto.Name, dto.Description);
        }
    }
}
