namespace Lab1_RestAPI.Data.DTOs
{
    public class DocumentResponseDto
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<DocumentTypeResponseDto> Types { get; set; } = new();
    }
}
