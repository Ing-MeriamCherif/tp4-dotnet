using Cinema.Models;

namespace Cinema.ViewModels;

public class MovieIndexViewModel
{
    public IReadOnlyList<Movie> Movies { get; init; } = [];
    public string? SortOrder { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }

    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    public string NameSortParam => SortOrder == "name" ? "name_desc" : "name";
    public string GenreSortParam => SortOrder == "genre" ? "genre_desc" : "genre";
}
