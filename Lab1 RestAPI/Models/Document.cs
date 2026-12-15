using System.ComponentModel.DataAnnotations;

namespace Lab1_RestAPI.Models
{
    public class Document : IEquatable<Document>
    {
        private Guid _id;
        private string? _title;
        private string? _content;
        private DateTime _createdAt;

        [Key]
        public Guid Id
        {
            get => _id;
            init => _id = value;
        }

        public string Title
        {
            get => _title!;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Назва документа не може бути порожньою.");
                _title = value.Trim();
            }
        }

        public string Content
        {
            get => _content!;
            set => _content = value ?? string.Empty;
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set
            {
                if (value > DateTime.Now)
                    throw new ArgumentException("Дата створення не може перевищувати теперішню.");
                _createdAt = value;
            }
        }

        public ICollection<DocumentType> DocumentTypes { get; set; } = new List<DocumentType>();

        public Document(string title, string content, DateTime createdAt)
        {
            _id = Guid.NewGuid();
            Title = title;
            Content = content;
            CreatedAt = createdAt;
        }

        public Document()
        {
            _id = Guid.NewGuid();
        }

        public bool IsEqual(Document other)
        {
            if (other is null) return false;
            return _id == other._id;
        }

        public bool Equals(Document? other) => IsEqual(other!);

        public override bool Equals(object? obj) => obj is Document doc && IsEqual(doc);

        public override int GetHashCode() => _id.GetHashCode();
    }
}