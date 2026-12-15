namespace Lab1_RestAPI.Configuration
{
    public class DocumentManagementSettings
    {
        public const string SectionName = "DocumentManagementSettings";

        private int _maxTypesPerDocument = 3;
        private int _maxReturnedItems = 50;
        private int _cacheDurationMinutes = 5;

        public int MaxTypesPerDocument
        {
            get => _maxTypesPerDocument;
            set => _maxTypesPerDocument = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(MaxTypesPerDocument), "Ліміт типів на документ має бути більшим за 0.");
        }

        public int MaxReturnedItems
        {
            get => _maxReturnedItems;
            set => _maxReturnedItems = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(MaxReturnedItems), "Максимальна кількість повертаних елементів має бути більшою за 0.");
        }

        public bool EnableCaching { get; set; } = true;

        public int CacheDurationMinutes
        {
            get => _cacheDurationMinutes; 
            set => _cacheDurationMinutes = value > 0 ? value : throw new ArgumentOutOfRangeException(nameof(CacheDurationMinutes), "Тривалість кешування має бути більшою за 0 хвилин.");
        }
    }
}
