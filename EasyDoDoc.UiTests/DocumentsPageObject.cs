using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace EasyDoDoc.UiTests
{
    internal sealed class DocumentsPageObject : IDisposable
    {
        public IWebDriver Driver { get; }
        public WebDriverWait Wait { get; }

        private static readonly By AlertBox = By.CssSelector("#alertBox");
        private static readonly By TabDocumentsBtn = By.CssSelector("#tabDocumentsBtn");
        private static readonly By TabTypesBtn = By.CssSelector("#tabTypesBtn");
        private static readonly By DocumentsTabPanel = By.CssSelector("#documentsTab.tab-panel.active");
        private static readonly By TypesTabPanel = By.CssSelector("#typesTab.tab-panel.active");

        private static readonly By TypeNameInput = By.CssSelector("#typeName");
        private static readonly By TypeDescriptionInput = By.CssSelector("#typeDescription");
        private static readonly By TypeSubmitBtn = By.CssSelector("#typeSubmitBtn");
        private static readonly By TypesTableRows = By.CssSelector("#typesTableBody tr");

        private static readonly By DocTitleInput = By.CssSelector("#docTitle");
        private static readonly By DocContentInput = By.CssSelector("#docContent");
        private static readonly By DocSubmitBtn = By.CssSelector("#docSubmitBtn");
        private static readonly By DocStatusFilterSelect = By.CssSelector("#docStatusFilter");
        private static readonly By DocSearchInput = By.CssSelector("#docSearchInput");
        private static readonly By DocumentsTableRows = By.CssSelector("#documentsTableBody tr");

        private static readonly By DetailsCard = By.CssSelector("#docDetailsCard");
        private static readonly By SubmitForReviewBtn = By.CssSelector("#submitForReviewBtn");
        private static readonly By ToggleReviewFormBtn = By.CssSelector("#toggleReviewFormBtn");
        private static readonly By ReviewForm = By.CssSelector("#reviewForm");
        private static readonly By ReviewerNameInput = By.CssSelector("#reviewerNameInput");
        private static readonly By ReviewDecisionSelect = By.CssSelector("#reviewDecisionSelect");
        private static readonly By ReviewCommentInput = By.CssSelector("#reviewCommentInput");
        private static readonly By SubmitReviewBtn = By.CssSelector("#submitReviewBtn");
        private static readonly By ReopenReasonInput = By.CssSelector("#reopenReasonInput");
        private static readonly By ReopenDocBtn = By.CssSelector("#reopenDocBtn");
        private static readonly By ReviewsListItems = By.CssSelector("#docReviewsList ul li");

        public DocumentsPageObject(IWebDriver driver, string baseUrl)
        {
            Driver = driver;
            Wait = new WebDriverWait(driver, TimeSpan.FromSeconds(TestConstants.DefaultTimeoutSeconds));
            Driver.Navigate().GoToUrl(baseUrl);
            Wait.Until(d => d.FindElement(DocTitleInput).Displayed);
        }

        public string GetInputValue(By locator)
        {
            return Wait.Until(d => d.FindElement(locator)).GetAttribute("value") ?? string.Empty;
        }

        public string GetSelectedStatusFilterValue()
        {
            var select = new SelectElement(Wait.Until(d => d.FindElement(DocStatusFilterSelect)));
            return select.SelectedOption.GetAttribute("value") ?? string.Empty;
        }

        public bool IsDetailsCardVisible()
        {
            var elements = Driver.FindElements(DetailsCard);
            return elements.Count > 0 && !(elements[0].GetAttribute("class") ?? string.Empty).Contains("hidden");
        }

        public string GetReviewsListText()
        {
            var elements = Driver.FindElements(By.CssSelector("#docReviewsList"));
            return elements.Count > 0 ? elements[0].Text : string.Empty;
        }

        public bool IsDocumentPresentInTable(string title)
        {
            return Driver.FindElements(DocumentsTableRows)
                .Any(r => r.Text.Contains(title, StringComparison.Ordinal));
        }

        public bool IsTypePresentInTable(string typeName)
        {
            return Driver.FindElements(TypesTableRows)
                .Any(r => r.Text.Contains(typeName, StringComparison.Ordinal));
        }

        public void SwitchToTypesTab()
        {
            Wait.Until(d => d.FindElement(TabTypesBtn).Displayed);
            Driver.FindElement(TabTypesBtn).Click();
            Wait.Until(d => d.FindElement(TypesTabPanel).Displayed);
        }

        public void SwitchToDocumentsTab()
        {
            Wait.Until(d => d.FindElement(TabDocumentsBtn).Displayed);
            Driver.FindElement(TabDocumentsBtn).Click();
            Wait.Until(d => d.FindElement(DocumentsTabPanel).Displayed);
        }

        public void CreateDocumentType(string name, string description = TestConstants.DefaultTypeDescription)
        {
            SwitchToTypesTab();
            var nameEl = Wait.Until(d => d.FindElement(TypeNameInput));
            nameEl.Clear();
            nameEl.SendKeys(name);

            var descEl = Driver.FindElement(TypeDescriptionInput);
            descEl.Clear();
            descEl.SendKeys(description);

            Driver.FindElement(TypeSubmitBtn).Click();
            var alertText = WaitForAlertVisible();
            if (alertText.Contains("Помилка", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Не вдалося створити тип документа '{name}': {alertText}");
            }
            SwitchToDocumentsTab();
        }

        public void SelectTypeCheckboxByLabel(string typeName)
        {
            Wait.Until(d =>
            {
                var labels = d.FindElements(By.CssSelector("#docTypesCheckboxes label.checkbox-item"));
                var targetLabel = labels.FirstOrDefault(l =>
                    l.Text.Trim().Equals(typeName, StringComparison.Ordinal));
                if (targetLabel == null) return false;

                var checkbox = targetLabel.FindElement(By.CssSelector("input[type='checkbox']"));
                if (!checkbox.Selected)
                {
                    ((IJavaScriptExecutor)Driver).ExecuteScript(
                        "arguments[0].scrollIntoView({block: 'center'});", targetLabel);
                    targetLabel.Click();
                }

                return checkbox.Selected;
            });
        }

        public void CreateDocument(string title, string content, params string[] typeNames)
        {
            var titleEl = Wait.Until(d => d.FindElement(DocTitleInput));
            titleEl.Clear();
            titleEl.SendKeys(title);

            var contentEl = Driver.FindElement(DocContentInput);
            contentEl.Clear();
            contentEl.SendKeys(content);

            foreach (var typeName in typeNames)
            {
                SelectTypeCheckboxByLabel(typeName);
            }

            Driver.FindElement(DocSubmitBtn).Click();
            WaitForAlertVisible();
        }

        public void OpenDocumentDetails(string title)
        {
            var row = Wait.Until(d =>
                d.FindElements(DocumentsTableRows)
                    .FirstOrDefault(r => r.Text.Contains(title, StringComparison.Ordinal)))!;

            row.FindElement(By.CssSelector("button.btn-secondary")).Click();
            Wait.Until(d => !d.FindElement(DetailsCard).GetAttribute("class")!.Contains("hidden"));
        }

        public void SubmitCurrentDocumentForReview()
        {
            Wait.Until(d => d.FindElement(SubmitForReviewBtn).Displayed);
            Driver.FindElement(SubmitForReviewBtn).Click();
            WaitForAlertVisible();
        }

        public void OpenReviewForm()
        {
            var form = Driver.FindElement(ReviewForm);
            if (form.GetAttribute("class")!.Contains("hidden"))
            {
                Driver.FindElement(ToggleReviewFormBtn).Click();
                Wait.Until(d => !d.FindElement(ReviewForm).GetAttribute("class")!.Contains("hidden"));
            }
        }

        public void AddReview(string reviewerName, string decision, string comment)
        {
            OpenReviewForm();

            var reviewerEl = Driver.FindElement(ReviewerNameInput);
            reviewerEl.Clear();
            reviewerEl.SendKeys(reviewerName);

            var select = new SelectElement(Driver.FindElement(ReviewDecisionSelect));
            select.SelectByValue(decision);

            var commentEl = Driver.FindElement(ReviewCommentInput);
            commentEl.Clear();
            commentEl.SendKeys(comment);

            Driver.FindElement(SubmitReviewBtn).Click();
            WaitForAlertVisible();
        }

        public void ReopenCurrentDocument(string reason)
        {
            var reasonEl = Driver.FindElement(ReopenReasonInput);
            reasonEl.Clear();
            reasonEl.SendKeys(reason);

            Driver.FindElement(ReopenDocBtn).Click();
            WaitForAlertVisible();
        }

        public void ClickDeleteDocumentByTitle(string title)
        {
            var row = Wait.Until(d =>
                d.FindElements(DocumentsTableRows)
                    .FirstOrDefault(r => r.Text.Contains(title, StringComparison.Ordinal)))!;

            row.FindElement(By.CssSelector("button.btn-danger")).Click();
            WaitForAlertVisible();
        }

        public void ClickDeleteTypeByName(string name)
        {
            SwitchToTypesTab();
            var row = Wait.Until(d =>
                d.FindElements(TypesTableRows)
                    .FirstOrDefault(r => r.Text.Contains(name, StringComparison.Ordinal)))!;

            row.FindElement(By.CssSelector("button.btn-danger")).Click();
            WaitForAlertVisible();
        }

        public void FilterByStatus(string statusValue)
        {
            var select = new SelectElement(Wait.Until(d => d.FindElement(DocStatusFilterSelect)));
            select.SelectByValue(statusValue);
        }

        public void SearchByTitle(string query)
        {
            var input = Wait.Until(d => d.FindElement(DocSearchInput));
            input.Clear();
            input.SendKeys(query);
        }

        public string WaitForAlertVisible()
        {
            var alert = Wait.Until(d =>
            {
                var el = d.FindElement(AlertBox);
                return !el.GetAttribute("class")!.Contains("hidden") && !string.IsNullOrWhiteSpace(el.Text)
                    ? el
                    : null;
            })!;
            return alert.Text;
        }

        public string WaitForAlertContains(string expectedSubstring)
        {
            Wait.Until(d =>
            {
                var el = d.FindElement(AlertBox);
                return !el.GetAttribute("class")!.Contains("hidden") &&
                       el.Text.Contains(expectedSubstring, StringComparison.Ordinal);
            });
            return Driver.FindElement(AlertBox).Text;
        }
        public string GetCurrentAlertText()
        {
            var elements = Driver.FindElements(AlertBox);
            if (elements.Count == 0) return string.Empty;
            var el = elements[0];
            return el.GetAttribute("class")!.Contains("hidden") ? string.Empty : el.Text;
        }


        public string GetDocumentRowText(string title)
        {
            try
            {
                var row = Wait.Until(d =>
                    d.FindElements(DocumentsTableRows)
                        .FirstOrDefault(r => r.Text.Contains(title, StringComparison.Ordinal)))!;
                return row.Text;
            }
            catch (WebDriverTimeoutException ex)
            {
                var alert = GetCurrentAlertText();
                var rowsPreview = string.Join(" | ", Driver.FindElements(DocumentsTableRows).Select(r => r.Text.Replace("\r\n", " ")));
                throw new WebDriverTimeoutException(
                    $"{ex.Message} | Title='{title}' | Alert='{alert}' | Rows=[{rowsPreview}]",
                    ex);
            }
        }

        public int GetReviewsCount()
        {
            return Driver.FindElements(ReviewsListItems).Count;
        }
        public string WaitForElementTextNotEmpty(By locator)
        {
            var el = Wait.Until(d =>
            {
                var found = d.FindElement(locator);
                return !string.IsNullOrWhiteSpace(found.Text) ? found : null;
            })!;
            return el.Text;
        }

        public string WaitForDocumentRowContains(string title, string expectedSubstring)
        {
            try
            {
                var row = Wait.Until(d =>
                    d.FindElements(DocumentsTableRows)
                        .FirstOrDefault(r => r.Text.Contains(title, StringComparison.Ordinal) &&
                                             r.Text.Contains(expectedSubstring, StringComparison.Ordinal)))!;
                return row.Text;
            }
            catch (WebDriverTimeoutException ex)
            {
                var alert = GetCurrentAlertText();
                var rowsPreview = string.Join(" | ", Driver.FindElements(DocumentsTableRows).Select(r => r.Text.Replace("\r\n", " ")));
                throw new WebDriverTimeoutException(
                    $"{ex.Message} | Title='{title}', Expected='{expectedSubstring}' | Alert='{alert}' | Rows=[{rowsPreview}]",
                    ex);
            }
        }

        public int WaitForReviewsCount(int expectedCount)
        {
            try
            {
                Wait.Until(d => d.FindElements(ReviewsListItems).Count == expectedCount);
                return Driver.FindElements(ReviewsListItems).Count;
            }
            catch (WebDriverTimeoutException ex)
            {
                var alert = GetCurrentAlertText();
                var actualCount = Driver.FindElements(ReviewsListItems).Count;
                var reviewsText = GetReviewsListText().Replace("\r\n", " ");
                throw new WebDriverTimeoutException(
                    $"{ex.Message} | ExpectedCount={expectedCount}, ActualCount={actualCount} | Alert='{alert}' | ReviewsText='{reviewsText}'",
                    ex);
            }
        }


        public void Dispose()
        {
            Driver.Quit();
            Driver.Dispose();
        }
    }
}

