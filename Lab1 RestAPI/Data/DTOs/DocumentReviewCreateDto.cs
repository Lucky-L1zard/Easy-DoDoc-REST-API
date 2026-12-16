using Lab1_RestAPI.Models;

namespace Lab1_RestAPI.Data.DTOs
{
    public class DocumentReviewCreateDto
    {
        public string ReviewerName { get; set; } = string.Empty;
        public ReviewDecision Decision { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime? ReviewedAt { get; set; }
    }

    public class DocumentReviewResponseDto
    {
        public Guid Id { get; set; }
        public Guid DocumentId { get; set; }
        public string ReviewerName { get; set; } = string.Empty;
        public ReviewDecision Decision { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
    }
}