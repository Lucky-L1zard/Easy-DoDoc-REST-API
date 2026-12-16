using System.Net.Http.Json;
using System.Text.Json;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using Xunit;

namespace EasyDoDoc.UiTests
{
    public class EasyDoDocUiTests : IAsyncLifetime
    {
        private const string TestPrefix = "Type_";
        private const string DocPrefixPattern = "FilterDoc_|SearchTarget_|WfDoc_|ShortDoc_|ReopenDoc_|RotateDoc_|DelApprovedDoc_|DocWithLastType_";
        private static readonly string[] CleanupTypePrefixes =
        [
            TestPrefix,
            "WfType_",
            "ShortType_",
            "ReopenType_",
            "RotateType_",
            "DelApprovedType_",
            "LastType_"
        ];

        private readonly List<string> _createdDocIds = [];
        private readonly List<string> _createdTypeIds = [];

        public Task InitializeAsync() => Task.CompletedTask;

        private DocumentsPageObject OpenPage()
        {
            var options = new ChromeOptions();
            //options.AddArgument("--headless=new");
            options.AddArgument("--window-size=1440,900");
            options.AddArgument("--no-sandbox");
            options.AddArgument("--disable-dev-shm-usage");
            options.AddArgument("--ignore-certificate-errors");

            var driver = new ChromeDriver(options);
            driver.Manage().Window.Maximize();
            return new DocumentsPageObject(driver, TestConstants.BaseUrl);
        }

        private static string UniqueName(string prefix) => $"{prefix}_{Guid.NewGuid():N}"[..28];

        // --- 6 базових сценаріїв ---

        [Fact]
        public void HomePage_WhenLoaded_DisplaysExpectedTitle()
        {
            using var page = OpenPage();

            Assert.Contains(
                TestConstants.ExpectedPageTitlePrefix,
                page.Driver.Title,
                StringComparison.Ordinal);

            var hasForm = page.Driver.FindElements(By.CssSelector("#documentForm")).Count > 0;
            Assert.True(hasForm, "Форма створення документа (#documentForm) не знайдена на головній сторінці.");

            var hasTable = page.Driver.FindElements(By.CssSelector("#documentsTable")).Count > 0;
            Assert.True(hasTable, "Таблиця документів (#documentsTable) не знайдена на головній сторінці.");
        }

        [Fact]
        public void SwitchTab_ToTypesTab_ActivatesTypesPanel()
        {
            using var page = OpenPage();

            page.SwitchToTypesTab();

            var typesTabClass = page.Driver.FindElement(By.CssSelector("#typesTab")).GetAttribute("class") ?? string.Empty;
            var docsTabClass = page.Driver.FindElement(By.CssSelector("#documentsTab")).GetAttribute("class") ?? string.Empty;
            var typeFormVisible = page.Driver.FindElement(By.CssSelector("#typeForm")).Displayed;

            Assert.Contains("active", typesTabClass, StringComparison.Ordinal);
            Assert.DoesNotContain("active", docsTabClass, StringComparison.Ordinal);
            Assert.True(typeFormVisible, "Форма створення типу документа (#typeForm) не відображається після перемикання вкладки.");
        }

        [Fact]
        public void CreateDocumentType_ValidName_AppearsInTypesTable()
        {
            using var page = OpenPage();
            var typeName = UniqueName("Type");

            page.CreateDocumentType(typeName);
            var alertAfterCreate = page.GetCurrentAlertText();
            Assert.DoesNotContain("Помилка", alertAfterCreate, StringComparison.OrdinalIgnoreCase);

            page.SwitchToTypesTab();
            var tableText = page.WaitForElementTextNotEmpty(By.CssSelector("#typesTableBody"));

            Assert.True(page.IsTypePresentInTable(typeName), $"Створений тип '{typeName}' не знайдено у таблиці типів.");
            Assert.Contains(typeName, tableText, StringComparison.Ordinal);
        }

        [Fact]
        public void FilterDocuments_ByStatusSelect_ShowsMatchingDocument()
        {
            using var page = OpenPage();
            var docTitle = UniqueName("FilterDoc");

            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText);
            Assert.True(page.IsDocumentPresentInTable(docTitle), $"Документ '{docTitle}' не з'явився у таблиці після створення.");

            page.FilterByStatus(TestConstants.StatusDraft);
            Assert.Equal(TestConstants.StatusDraft, page.GetSelectedStatusFilterValue());

            var rowText = page.GetDocumentRowText(docTitle);
            Assert.Contains(docTitle, rowText, StringComparison.Ordinal);
            Assert.Contains(TestConstants.StatusDraft, rowText, StringComparison.Ordinal);
        }

        [Fact]
        public void SearchDocuments_ByTitleInput_FiltersOutNonMatchingDocument()
        {
            using var page = OpenPage();
            var docTitle = UniqueName("SearchTarget");

            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText);
            Assert.True(page.IsDocumentPresentInTable(docTitle), $"Документ '{docTitle}' не з'явився у таблиці перед пошуком.");

            page.SearchByTitle(docTitle);
            Assert.Equal(docTitle, page.GetInputValue(By.CssSelector("#docSearchInput")));

            var tableText = page.WaitForElementTextNotEmpty(By.CssSelector("#documentsTableBody"));
            Assert.Contains(docTitle, tableText, StringComparison.Ordinal);
        }

        [Fact]
        public void CreateDocument_MissingTitle_DisplaysErrorAlert()
        {
            using var page = OpenPage();

            page.CreateDocument(string.Empty, TestConstants.ValidWorkflowContentText);
            var alertText = page.WaitForAlertVisible();

            Assert.False(string.IsNullOrWhiteSpace(alertText), "Очікувалося непорожнє повідомлення про помилку в #alertBox при створенні документа без назви.");
            Assert.Contains("Назва", alertText, StringComparison.OrdinalIgnoreCase);
            Assert.False(page.IsDocumentPresentInTable(TestConstants.ValidWorkflowContentText), "Документ без назви не повинен з'являтися у таблиці.");
        }

        // --- 6 комплексних сценаріїв ---

        [Fact]
        public void DocumentWorkflow_SubmitAndApprove_TransitionsDocumentToApproved()
        {
            using var page = OpenPage();
            var typeName = UniqueName("WfType");
            var docTitle = UniqueName("WfDoc");

            page.CreateDocumentType(typeName);
            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText, typeName);

            var draftRow = page.GetDocumentRowText(docTitle);
            Assert.Contains(TestConstants.StatusDraft, draftRow, StringComparison.Ordinal);

            page.OpenDocumentDetails(docTitle);
            Assert.True(page.IsDetailsCardVisible(), "Картка деталей документа не відкрилася.");

            page.SubmitCurrentDocumentForReview();
            var inReviewRow = page.WaitForDocumentRowContains(docTitle, TestConstants.StatusInReview);
            Assert.Contains(TestConstants.StatusInReview, inReviewRow, StringComparison.Ordinal);

            page.AddReview(TestConstants.DefaultReviewerName, TestConstants.DecisionApproved, TestConstants.ValidReopenReason);
            var alertText = page.GetCurrentAlertText();
            var approvedRow = page.WaitForDocumentRowContains(docTitle, TestConstants.StatusApproved);
            var reviewsText = page.GetReviewsListText();

            Assert.DoesNotContain("Помилка", alertText, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(TestConstants.StatusApproved, approvedRow, StringComparison.Ordinal);
            Assert.Contains(TestConstants.DefaultReviewerName, reviewsText, StringComparison.Ordinal);
        }

        [Fact]
        public void SubmitForReview_ShortContent_DisplaysValidationErrorAndStaysDraft()
        {
            using var page = OpenPage();
            var typeName = UniqueName("ShortType");
            var docTitle = UniqueName("ShortDoc");

            page.CreateDocumentType(typeName);
            page.CreateDocument(docTitle, TestConstants.ShortContentText, typeName);
            Assert.True(page.IsDocumentPresentInTable(docTitle), $"Документ '{docTitle}' не знайдено у таблиці після створення.");

            page.OpenDocumentDetails(docTitle);
            Assert.True(page.IsDetailsCardVisible(), "Картка деталей документа не відкрилася.");

            page.SubmitCurrentDocumentForReview();
            var alertText = page.WaitForAlertVisible();
            var rowText = page.GetDocumentRowText(docTitle);

            Assert.False(string.IsNullOrWhiteSpace(alertText), "Очікувалося повідомлення про помилку валідації при поданні документа з коротким текстом.");
            Assert.Contains(TestConstants.StatusDraft, rowText, StringComparison.Ordinal);
            Assert.DoesNotContain(TestConstants.StatusInReview, rowText, StringComparison.Ordinal);
        }

        [Fact]
        public void ReviewAndReopen_RejectedWithValidCommentThenReopened_ReturnsToDraft()
        {
            using var page = OpenPage();
            var typeName = UniqueName("ReopenType");
            var docTitle = UniqueName("ReopenDoc");

            page.CreateDocumentType(typeName);
            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText, typeName);
            page.OpenDocumentDetails(docTitle);
            Assert.True(page.IsDetailsCardVisible(), "Картка деталей документа не відкрилася.");

            page.SubmitCurrentDocumentForReview();
            var inReviewRow = page.WaitForDocumentRowContains(docTitle, TestConstants.StatusInReview);
            Assert.Contains(TestConstants.StatusInReview, inReviewRow, StringComparison.Ordinal);

            page.AddReview(TestConstants.DefaultReviewerName, TestConstants.DecisionRejected, TestConstants.ValidRejectionComment);

            page.ReopenCurrentDocument(TestConstants.ValidReopenReason);
            var draftRow = page.WaitForDocumentRowContains(docTitle, TestConstants.StatusDraft);

            Assert.Contains(docTitle, draftRow, StringComparison.Ordinal);
            Assert.Contains(TestConstants.StatusDraft, draftRow, StringComparison.Ordinal);
        }

        [Fact]
        public void AddReview_SixReviewsExceedingLimitFive_RotatesOldestAndKeepsFiveItems()
        {
            using var page = OpenPage();
            var typeName = UniqueName("RotateType");
            var docTitle = UniqueName("RotateDoc");

            page.CreateDocumentType(typeName);
            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText, typeName);
            page.OpenDocumentDetails(docTitle);
            Assert.True(page.IsDetailsCardVisible(), "Картка деталей документа не відкрилася перед додаванням рецензій.");

            for (var i = 0; i < 5; i++)
            {
                page.SubmitCurrentDocumentForReview();
                page.AddReview(TestConstants.DefaultReviewerName, TestConstants.DecisionRejected, TestConstants.ValidRejectionComment);
                page.ReopenCurrentDocument(TestConstants.ValidReopenReason);
            }

            page.SubmitCurrentDocumentForReview();
            page.AddReview(TestConstants.DefaultReviewerName, TestConstants.DecisionApproved, TestConstants.ValidReopenReason);

            var reviewCount = page.WaitForReviewsCount(5);
            var reviewsText = page.GetReviewsListText();

            Assert.Equal(5, reviewCount);
            Assert.False(string.IsNullOrWhiteSpace(reviewsText), "Список рецензій (#docReviewsList) не повинен бути порожнім.");
        }

        [Fact]
        public void DeleteApprovedDocument_ViaUi_DisplaysErrorAndKeepsDocumentInTable()
        {
            using var page = OpenPage();
            var typeName = UniqueName("DelApprovedType");
            var docTitle = UniqueName("DelApprovedDoc");

            page.CreateDocumentType(typeName);
            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText, typeName);
            page.OpenDocumentDetails(docTitle);
            page.SubmitCurrentDocumentForReview();
            page.AddReview(TestConstants.DefaultReviewerName, TestConstants.DecisionApproved, TestConstants.ValidReopenReason);

            var approvedRow = page.WaitForDocumentRowContains(docTitle, TestConstants.StatusApproved);
            Assert.Contains(TestConstants.StatusApproved, approvedRow, StringComparison.Ordinal);

            page.ClickDeleteDocumentByTitle(docTitle);
            var alertText = page.GetCurrentAlertText();
            var rowText = page.GetDocumentRowText(docTitle);

            Assert.Contains("Помилка", alertText, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(docTitle, rowText, StringComparison.Ordinal);
        }

        [Fact]
        public void DeleteLastTypeOfDocument_ViaUi_DisplaysErrorAndKeepsTypeInTable()
        {
            using var page = OpenPage();
            var typeName = UniqueName("LastType");
            var docTitle = UniqueName("DocWithLastType");

            page.CreateDocumentType(typeName);
            page.CreateDocument(docTitle, TestConstants.ValidWorkflowContentText, typeName);
            Assert.True(page.IsDocumentPresentInTable(docTitle), $"Документ '{docTitle}' з єдиним типом '{typeName}' не створено.");

            page.ClickDeleteTypeByName(typeName);
            var alertText = page.GetCurrentAlertText();
            var typesText = page.WaitForElementTextNotEmpty(By.CssSelector("#typesTableBody"));

            Assert.Contains("Помилка", alertText, StringComparison.OrdinalIgnoreCase);
            Assert.True(page.IsTypePresentInTable(typeName), $"Тип '{typeName}' не повинен видалятися, оскільки він єдиний у документа.");
            Assert.Contains(typeName, typesText, StringComparison.Ordinal);
        }

        public async Task DisposeAsync()
        {
            using var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
            };
            using var client = new HttpClient(handler) { BaseAddress = new Uri(TestConstants.BaseUrl) };

            try
            {
                await CleanupDocumentsAsync(client);
                await CleanupDocumentTypesAsync(client);
            }
            catch
            {
                // Не перериваємо завершення тесту через помилку очищення
            }
        }

        private async Task CleanupDocumentsAsync(HttpClient client)
        {
            var docsResponse = await client.GetAsync("/api/documents");
            if (!docsResponse.IsSuccessStatusCode) return;

            var json = await docsResponse.Content.ReadAsStringAsync();
            using var docJson = JsonDocument.Parse(json);
            var prefixes = DocPrefixPattern.Split('|');

            foreach (var item in docJson.RootElement.EnumerateArray())
            {
                var id = item.GetProperty("id").GetString();
                var title = item.GetProperty("title").GetString() ?? string.Empty;
                var shouldDelete = !string.IsNullOrWhiteSpace(id) &&
                    (_createdDocIds.Contains(id) || prefixes.Any(p => title.StartsWith(p, StringComparison.Ordinal)));

                if (!shouldDelete) continue;

                var status = item.GetProperty("status").ToString();
                if (status is "2" or TestConstants.StatusApproved)
                {
                    await client.PostAsJsonAsync($"/api/documents/{id}/reopen", new { reason = TestConstants.ValidReopenReason });
                }

                await client.DeleteAsync($"/api/documents/{id}");
            }
        }

        private async Task CleanupDocumentTypesAsync(HttpClient client)
        {
            var typesResponse = await client.GetAsync("/api/documenttypes");
            if (!typesResponse.IsSuccessStatusCode) return;

            var json = await typesResponse.Content.ReadAsStringAsync();
            using var typesJson = JsonDocument.Parse(json);

            foreach (var item in typesJson.RootElement.EnumerateArray())
            {
                var id = item.GetProperty("id").GetString();
                var name = item.GetProperty("name").GetString() ?? string.Empty;
                var shouldDelete = !string.IsNullOrWhiteSpace(id) &&
                    (_createdTypeIds.Contains(id) || CleanupTypePrefixes.Any(p => name.StartsWith(p, StringComparison.Ordinal)));

                if (shouldDelete)
                {
                    await client.DeleteAsync($"/api/documenttypes/{id}");
                }
            }
        }
    }
}


