namespace Application.Options
{
    public sealed class ExamSessionStartOptions
    {
        public const string SectionName = "ExamSessionStart";

        public int IntervalSeconds { get; set; } = 15;
    }
}
