namespace Domain.Shared
{
    public sealed class ConcurrencyConflictException : Exception
    {
        public ConcurrencyConflictException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }
}
