using System.ComponentModel.DataAnnotations;

namespace Lab1_RestAPI.Models
{
    public class DocumentType : IEquatable<DocumentType>
    {
        private Guid _id;
        private string? _name;
        private string? _description;

        [Key]
        public Guid Id
        {
            get => _id;
            init => _id = value;
        }

        public string Name
        {
            get => _name!;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Назва типу документа не може бути порожньою.", nameof(value));
                _name = value.Trim();
            }
        }

        public string Description
        {
            get => _description!;
            set => _description = value ?? string.Empty;
        }

        public ICollection<Document> Documents { get; set; } = new List<Document>();

        public DocumentType(string name, string description)
        {
            _id = Guid.NewGuid();
            Name = name;
            Description = description;
        }

        public DocumentType()
        {
            _id = Guid.NewGuid();
        }

        public bool IsEqual(DocumentType other)
        {
            if (other is null) return false;
            return _id == other._id;
        }

        public bool Equals(DocumentType? other) => IsEqual(other!);

        public override bool Equals(object? obj) => obj is DocumentType dt && IsEqual(dt);

        public override int GetHashCode() => _id.GetHashCode();
    }
}