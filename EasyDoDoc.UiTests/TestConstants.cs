namespace EasyDoDoc.UiTests
{
    internal static class TestConstants
    {
        public const string BaseUrl = "https://localhost:7174/index.html?";
        public const string ExpectedPageTitlePrefix = "Easy DoDoc";
        public const string DefaultTypeDescription = "Automated UI test document type";
        public const string ShortContentText = "Short text";
        public const string ValidWorkflowContentText = "Full contract content exceeding twenty characters for review.";
        public const string DefaultReviewerName = "QA Reviewer";
        public const string ValidRejectionComment = "Requires clarification in clause four.";
        public const string ShortRejectionComment = "Too short";
        public const string ValidReopenReason = "Update annex details";
        public const string ShortReopenReason = "Fix";
        public const string StatusDraft = "Draft";
        public const string StatusInReview = "InReview";
        public const string StatusApproved = "Approved";
        public const string StatusRejected = "Rejected";
        public const string DecisionApproved = "Approved";
        public const string DecisionRejected = "Rejected";
        public const int DefaultTimeoutSeconds = 10;
    }
}
