namespace MHMart.ViewModels;

public class PaginationViewModel
{
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalItems { get; set; }
    public int PageSize { get; set; }
    public string Action { get; set; } = "Index";
    public string Controller { get; set; } = "Products";
    public Dictionary<string, string?> RouteValues { get; set; } = new();

    public bool HasPreviousPage => CurrentPage > 1;
    public bool HasNextPage => CurrentPage < TotalPages;
    public int FirstItemIndex => TotalItems == 0 ? 0 : ((CurrentPage - 1) * PageSize) + 1;
    public int LastItemIndex => Math.Min(CurrentPage * PageSize, TotalItems);
}
