using Cinema.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Cinema.ViewModels;

public class MovieIndexViewModel
{
    public required PagedResult<Movie> Result { get; init; }
    public string? SortOrder { get; init; }
    public string? Keyword { get; init; }
    public Guid? GenreId { get; init; }
    public bool OnlyAvailable { get; init; }
    public IEnumerable<SelectListItem> Genres { get; init; } = [];

    public string NameSortParam => SortOrder is null or "name" ? "name_desc" : "name";
    public string GenreSortParam => SortOrder == "genre" ? "genre_desc" : "genre";
}
