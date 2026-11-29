namespace API.Requests
{
    public abstract record PaginationRequest
    {
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 10;
    }
}
