namespace Cinema.ViewModels;

public record UserListItemVm(string Email, string? City, int? CustomerId, IList<string> Roles);
