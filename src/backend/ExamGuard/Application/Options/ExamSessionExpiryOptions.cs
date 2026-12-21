namespace Application.Options
{
    public sealed class ExamSessionExpiryOptions
    {
        public const string SectionName = "ExamSessionExpiry";

        public int IntervalMinutes { get; set; } = 1;
    }
}
