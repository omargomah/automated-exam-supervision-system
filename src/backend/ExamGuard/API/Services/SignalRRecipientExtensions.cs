namespace API.Services
{
    internal static class SignalRRecipientExtensions
    {
        public static IReadOnlyList<string> ToUserIds(this IReadOnlyList<Guid> recipientUserIds) =>
            recipientUserIds.Select(id => id.ToString()).ToList();
    }
}
