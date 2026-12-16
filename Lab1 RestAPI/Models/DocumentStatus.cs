namespace Lab1_RestAPI.Models
{
    public enum DocumentStatus
    {
        Draft = 0,
        InReview = 1,
        Approved = 2,
        Rejected = 3
    }
    public enum ReviewDecision
    {
        Approved = 1,
        Rejected = 2
    }
}