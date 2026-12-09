namespace Application.Helpers
{ // Paging keeps the API from returning huge lists at once.
    public record PagedList<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
}
