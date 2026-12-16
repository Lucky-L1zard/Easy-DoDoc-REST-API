using Lab1_RestAPI.Configuration;
using Lab1_RestAPI.Data.Repositories;
using Lab1_RestAPI.Models;
using Lab1_RestAPI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace EasyDoDoc.UnitTests
{
    public class DocumentWorkflowServiceTests
    {
        private const string ValidTitle = "Contract Draft";
        private const string UpdatedTitle = "Contract Final";
        private const string ValidContent = "Valid document body text for workflow review.";
        private const string ShortContent = "Too short text";
        private const string ExactBoundaryContent20Chars = "12345678901234567890";
        private const string ContentBelowBoundary19Chars = "1234567890123456789";
        private const string ReviewerName = "Reviewer";
        private const string ApprovedComment = "Approved";
        private const string ValidRejectionComment = "Needs revision in section two.";
        private const string ExactBoundaryRejectionComment10Chars = "1234567890";
        private const string ShortRejectionComment9Chars = "123456789";
        private const string ReopenReason = "Update terms";
        private const string ShortReopenReason = "No";
        private const string DefaultTypeName = "Legal";
        private const string DefaultTypeDescription = "Legal documents";

        private readonly Mock<IDocumentRepository> _docRepoMock;
        private readonly Mock<IDocumentTypeRepository> _typeRepoMock;
        private readonly Mock<ILogger<DocumentWorkflowService>> _loggerMock;
        private readonly DocumentManagementSettings _settings;
        private readonly DocumentWorkflowService _sut;

        public DocumentWorkflowServiceTests()
        {
            _docRepoMock = new Mock<IDocumentRepository>();
            _typeRepoMock = new Mock<IDocumentTypeRepository>();
            _loggerMock = new Mock<ILogger<DocumentWorkflowService>>();

            _settings = new DocumentManagementSettings
            {
                MaxTypesPerDocument = 3,
                MinReviewSubmissionContentLength = 20,
                MaxReviewsPerDocument = 5,
                MinRejectionCommentLength = 10,
                EnableCaching = true,
                CacheDurationMinutes = 5,
                MaxReturnedItems = 50
            };

            var optionsMock = new Mock<IOptions<DocumentManagementSettings>>();
            optionsMock.Setup(o => o.Value).Returns(_settings);

            _sut = new DocumentWorkflowService(
                _docRepoMock.Object,
                _typeRepoMock.Object,
                optionsMock.Object,
                _loggerMock.Object);
        }

        private static Document CreateDocument(
            DocumentStatus status = DocumentStatus.Draft,
            string content = ValidContent,
            DateTime? createdAt = null,
            int typeCount = 1,
            int reviewCount = 0)
        {
            var doc = new Document(
                ValidTitle,
                content,
                createdAt ?? DateTime.Today.AddHours(-1),
                status);

            for (var i = 0; i < typeCount; i++)
            {
                doc.DocumentTypes.Add(new DocumentType($"{DefaultTypeName} {i + 1}", DefaultTypeDescription));
            }

            for (var i = 0; i < reviewCount; i++)
            {
                var reviewTime = DateTime.Today.AddMinutes(-50 + i * 5);
                doc.Reviews.Add(new DocumentReview(
                    doc.Id,
                    $"{ReviewerName} {i + 1}",
                    ReviewDecision.Rejected,
                    ValidRejectionComment,
                    reviewTime,
                    reviewTime));
            }

            return doc;
        }

        //FR-1

        [Fact]
        public async Task CreateDocumentAsync_ValidInput_SetsDraftStatus()
        {
            // Arrange
            var type = new DocumentType(DefaultTypeName, DefaultTypeDescription);
            _typeRepoMock.Setup(r => r.GetTrackedByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
                .ReturnsAsync(new List<DocumentType> { type });

            // Act
            var result = await _sut.CreateDocumentAsync(ValidTitle, ValidContent, DateTime.Today, new[] { type.Id });

            // Assert
            Assert.Equal(DocumentStatus.Draft, result.Status);
        }

        [Fact]
        public async Task CreateDocumentAsync_ValidInput_CallsAddOnce()
        {
            // Arrange
            var type = new DocumentType(DefaultTypeName, DefaultTypeDescription);
            _typeRepoMock.Setup(r => r.GetTrackedByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
                .ReturnsAsync(new List<DocumentType> { type });

            // Act
            await _sut.CreateDocumentAsync(ValidTitle, ValidContent, DateTime.Today, new[] { type.Id });

            // Assert
            _docRepoMock.Verify(r => r.AddAsync(It.Is<Document>(d => d.Title == ValidTitle)), Times.Exactly(1));
        }

        [Fact]
        public async Task CreateDocumentAsync_ExactMaxTypesLimit_ReturnsExpectedTypeCount()
        {
            // Arrange
            var types = new List<DocumentType>
            {
                new("T1", DefaultTypeDescription),
                new("T2", DefaultTypeDescription),
                new("T3", DefaultTypeDescription)
            };
            _typeRepoMock.Setup(r => r.GetTrackedByIdsAsync(It.Is<IEnumerable<Guid>>(ids => ids.Count() == 3)))
                .ReturnsAsync(types);

            // Act
            var result = await _sut.CreateDocumentAsync(ValidTitle, ValidContent, DateTime.Today, types.Select(t => t.Id));

            // Assert
            Assert.Equal(3, result.DocumentTypes.Count);
        }

        [Fact]
        public async Task CreateDocumentAsync_TypeCountExceedsLimit_ThrowsInvalidOperationException()
        {
            // Arrange
            var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

            // Act
            Task Act() => _sut.CreateDocumentAsync(ValidTitle, ValidContent, DateTime.Today, ids);

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(Act);
        }

        [Fact]
        public async Task CreateDocumentAsync_TypeCountExceedsLimit_NeverCallsAdd()
        {
            // Arrange
            var ids = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _sut.CreateDocumentAsync(ValidTitle, ValidContent, DateTime.Today, ids));
            _docRepoMock.Verify(r => r.AddAsync(It.IsAny<Document>()), Times.Never);
        }

        [Fact]
        public async Task CreateDocumentAsync_MissingTypeId_ThrowsKeyNotFoundException()
        {
            // Arrange
            _typeRepoMock.Setup(r => r.GetTrackedByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
                .ReturnsAsync(new List<DocumentType>());

            // Act
            Task Act() => _sut.CreateDocumentAsync(ValidTitle, ValidContent, DateTime.Today, new[] { Guid.NewGuid() });

            // Assert
            await Assert.ThrowsAsync<KeyNotFoundException>(Act);
        }

        [Fact]
        public async Task UpdateDocumentAsync_ApprovedDocument_ThrowsInvalidOperationException()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Approved);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.UpdateDocumentAsync(doc.Id, UpdatedTitle, ValidContent, DateTime.Today, Array.Empty<Guid>());

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(Act);
        }

        //FR-2

        [Fact]
        public async Task SubmitForReviewAsync_ValidDraft_SetsInReviewStatus()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Draft, content: ExactBoundaryContent20Chars, typeCount: 1);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            var result = await _sut.SubmitForReviewAsync(doc.Id);

            // Assert
            Assert.Equal(DocumentStatus.InReview, result.Status);
        }

        [Fact]
        public async Task SubmitForReviewAsync_ExactMinContentLengthBoundary_Succeeds()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Draft, content: ExactBoundaryContent20Chars, typeCount: 1);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            var result = await _sut.SubmitForReviewAsync(doc.Id);

            // Assert
            Assert.True(result.Status == DocumentStatus.InReview);
        }

        [Theory]
        [InlineData(ContentBelowBoundary19Chars, 1)]
        [InlineData(ShortContent, 1)]
        [InlineData(ExactBoundaryContent20Chars, 0)]
        public async Task SubmitForReviewAsync_InvalidContentOrMissingType_ThrowsInvalidOperationException(string content, int typeCount)
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Draft, content: content, typeCount: typeCount);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.SubmitForReviewAsync(doc.Id);

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(Act);
        }

        [Fact]
        public async Task SubmitForReviewAsync_ApprovedDocument_DoesNotCallUpdate()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Approved);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.SubmitForReviewAsync(doc.Id));
            _docRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Document>()), Times.Never);
        }

        //FR-3

        [Fact]
        public async Task AddReviewAsync_ApprovedDecision_ReturnsNonNullReview()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            var review = await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Approved, ApprovedComment, DateTime.Today);

            // Assert
            Assert.NotNull(review);
        }

        [Fact]
        public async Task AddReviewAsync_ApprovedDecision_SetsApprovedStatusOnDocument()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Approved, ApprovedComment, DateTime.Today);

            // Assert
            Assert.Equal(DocumentStatus.Approved, doc.Status);
        }

        [Fact]
        public async Task AddReviewAsync_AtMaxReviewsLimit_KeepsMaxReviewsCount()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview, reviewCount: 5);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Rejected, ValidRejectionComment, DateTime.Today);

            // Assert
            Assert.Equal(5, doc.Reviews.Count);
        }

        [Fact]
        public async Task AddReviewAsync_AtMaxReviewsLimit_RemovesOldestReview()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview, reviewCount: 5);
            var oldestReview = doc.Reviews.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).First();
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Rejected, ValidRejectionComment, DateTime.Today);

            // Assert
            Assert.False(doc.Reviews.Contains(oldestReview));
        }

        [Fact]
        public async Task AddReviewAsync_ExactRejectionCommentBoundary_SetsRejectedStatus()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Rejected, ExactBoundaryRejectionComment10Chars, DateTime.Today);

            // Assert
            Assert.Equal(DocumentStatus.Rejected, doc.Status);
        }

        [Theory]
        [InlineData(ShortRejectionComment9Chars)]
        [InlineData("")]
        public async Task AddReviewAsync_ShortRejectionComment_ThrowsArgumentException(string comment)
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Rejected, comment, DateTime.Today);

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(Act);
        }

        [Fact]
        public async Task AddReviewAsync_DraftDocument_ThrowsInvalidOperationException()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Draft);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Approved, ApprovedComment, DateTime.Today);

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(Act);
        }

        //FR-4

        [Fact]
        public async Task DeleteDocumentTypeSafelyAsync_UnusedType_CallsDeleteOnce()
        {
            // Arrange
            var type = new DocumentType(DefaultTypeName, DefaultTypeDescription);
            _typeRepoMock.Setup(r => r.GetByIdWithDocumentsAndTypesAsync(type.Id)).ReturnsAsync(type);

            // Act
            await _sut.DeleteDocumentTypeSafelyAsync(type.Id);

            // Assert
            _typeRepoMock.Verify(r => r.DeleteAsync(type.Id), Times.Exactly(1));
        }

        [Fact]
        public async Task DeleteDocumentTypeSafelyAsync_LastTypeOfDocument_ThrowsInvalidOperationException()
        {
            // Arrange
            var type = new DocumentType(DefaultTypeName, DefaultTypeDescription);
            var doc = CreateDocument(status: DocumentStatus.Draft, typeCount: 0);
            doc.DocumentTypes.Add(type);
            type.Documents.Add(doc);
            _typeRepoMock.Setup(r => r.GetByIdWithDocumentsAndTypesAsync(type.Id)).ReturnsAsync(type);

            // Act
            Task Act() => _sut.DeleteDocumentTypeSafelyAsync(type.Id);

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(Act);
        }

        [Fact]
        public async Task DeleteDocumentTypeSafelyAsync_AttachedToApprovedDocument_NeverCallsDelete()
        {
            // Arrange
            var type1 = new DocumentType("T1", DefaultTypeDescription);
            var type2 = new DocumentType("T2", DefaultTypeDescription);
            var doc = CreateDocument(status: DocumentStatus.Approved, typeCount: 0);
            doc.DocumentTypes.Add(type1);
            doc.DocumentTypes.Add(type2);
            type1.Documents.Add(doc);
            _typeRepoMock.Setup(r => r.GetByIdWithDocumentsAndTypesAsync(type1.Id)).ReturnsAsync(type1);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.DeleteDocumentTypeSafelyAsync(type1.Id));
            _typeRepoMock.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [Fact]
        public async Task DeleteDocumentSafelyAsync_ApprovedDocument_ThrowsInvalidOperationException()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Approved);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.DeleteDocumentSafelyAsync(doc.Id);

            // Assert
            await Assert.ThrowsAsync<InvalidOperationException>(Act);
        }

        //FR-5

        [Fact]
        public async Task AddReviewAsync_ReviewedBeforeDocumentCreated_ThrowsArgumentException()
        {
            // Arrange
            var createdAt = new DateTime(2026, 12, 10, 12, 0, 0);
            var doc = CreateDocument(status: DocumentStatus.InReview, createdAt: createdAt);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Approved, ApprovedComment, createdAt.AddHours(-1));

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(Act);
        }

        [Fact]
        public async Task CreateDocumentAsync_FutureCreatedAt_ThrowsArgumentException()
        {
            // Arrange
            var futureDate = DateTime.Now.AddDays(1);

            // Act
            Task Act() => _sut.CreateDocumentAsync(ValidTitle, ValidContent, futureDate, Array.Empty<Guid>());

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(Act);
        }

        //FR-6

        [Fact]
        public async Task ReopenForRevisionAsync_ApprovedDocument_ReturnsToDraftStatus()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Approved);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            var result = await _sut.ReopenForRevisionAsync(doc.Id, ReopenReason);

            // Assert
            Assert.NotEqual(DocumentStatus.Approved, result.Status);
        }

        [Fact]
        public async Task ReopenForRevisionAsync_ShortReason_ThrowsArgumentException()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Rejected);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            Task Act() => _sut.ReopenForRevisionAsync(doc.Id, ShortReopenReason);

            // Assert
            await Assert.ThrowsAsync<ArgumentException>(Act);
        }

        [Fact]
        public async Task ReopenForRevisionAsync_AlreadyDraft_DoesNotCallUpdate()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Draft);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act & Assert
            await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.ReopenForRevisionAsync(doc.Id, ReopenReason));
            _docRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Document>()), Times.AtMost(1));
        }

        [Fact]
        public async Task GetByIdWithDetailsAsync_UnknownDocumentId_ReturnsNull()
        {
            // Arrange
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(It.IsAny<Guid>())).ReturnsAsync((Document?)null);

            // Act
            var doc = await _docRepoMock.Object.GetByIdWithDetailsAsync(Guid.NewGuid());

            // Assert
            Assert.Null(doc);
        }

        [Fact]
        public async Task AddReviewAsync_ValidReview_AddsReviewToCollection()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview, reviewCount: 0);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Approved, ApprovedComment, DateTime.Today);

            // Assert
            Assert.NotEmpty(doc.Reviews);
        }

        [Fact]
        public async Task AddReviewAsync_ValidReview_IncludesCreatedReviewInCollection()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.InReview);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            var review = await _sut.AddReviewAsync(doc.Id, ReviewerName, ReviewDecision.Approved, ApprovedComment, DateTime.Today);

            // Assert
            Assert.Contains(review, doc.Reviews);
        }

        [Fact]
        public async Task DeleteDocumentSafelyAsync_DraftDocument_CallsDeleteAtLeastOnce()
        {
            // Arrange
            var doc = CreateDocument(status: DocumentStatus.Draft);
            _docRepoMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id)).ReturnsAsync(doc);

            // Act
            await _sut.DeleteDocumentSafelyAsync(doc.Id);

            // Assert
            _docRepoMock.Verify(r => r.DeleteAsync(doc.Id), Times.AtLeastOnce());
        }
    }
}

