namespace Cinema.ViewModels;

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, string? Sql = null)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
