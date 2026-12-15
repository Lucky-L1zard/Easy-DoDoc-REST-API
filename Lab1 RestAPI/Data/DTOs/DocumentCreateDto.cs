namespace Lab1_RestAPI.Data.DTOs
{
    public class DocumentCreateDto
    {
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<Guid> TypeIds { get; set; } = new();
    }
}
