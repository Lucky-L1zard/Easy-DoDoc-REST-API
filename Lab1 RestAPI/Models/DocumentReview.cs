using System.ComponentModel.DataAnnotations;

namespace Lab1_RestAPI.Models
{
    public class DocumentReview : IEquatable<DocumentReview>
    {
        private Guid _id;
        private Guid _documentId;
        private string _reviewerName = string.Empty;
        private string _comment = string.Empty;
        private DateTime _createdAt;
        private DateTime? _reviewedAt;

        [Key]
        public Guid Id
        {
            get => _id;
            init => _id = value;
        }

        public Guid DocumentId
        {
            get => _documentId;
            set
            {
                if (value == Guid.Empty)
                    throw new ArgumentException("Ідентифікатор документа не може бути порожнім.", nameof(value));
                _documentId = value;
            }
        }

        public Document? Document { get; set; }

        public string ReviewerName
        {
            get => _reviewerName;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Ім'я рецензента не може бути порожнім.", nameof(value));
                _reviewerName = value.Trim();
            }
        }

        public ReviewDecision Decision { get; set; }

        public string Comment
        {
            get => _comment;
            set => _comment = value?.Trim() ?? string.Empty;
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set => _createdAt = value;
        }

        public DateTime? ReviewedAt
        {
            get => _reviewedAt;
            set => _reviewedAt = value;
        }

        public DocumentReview()
        {
            _id = Guid.NewGuid();
            _createdAt = DateTime.UtcNow;
        }

        public DocumentReview(
            Guid documentId,
            string reviewerName,
            ReviewDecision decision,
            string comment,
            DateTime? createdAt = null,
            DateTime? reviewedAt = null)
        {
            _id = Guid.NewGuid();
            DocumentId = documentId;
            ReviewerName = reviewerName;
            Decision = decision;
            Comment = comment;
            _createdAt = createdAt ?? DateTime.UtcNow;
            _reviewedAt = reviewedAt ?? DateTime.UtcNow;
        }

        public bool Equals(DocumentReview? other) => other is not null && _id == other._id;
        public override bool Equals(object? obj) => obj is DocumentReview review && Equals(review);
        public override int GetHashCode() => _id.GetHashCode();
    }
}
