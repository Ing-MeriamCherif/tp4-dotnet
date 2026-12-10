namespace Cinema.ViewModels;

public class CustomerListItemViewModel
{
    public string Name { get; init; } = "";
    public string? Email { get; init; }
    public string MembershipName { get; init; } = "";
    public int DiscountPercent { get; init; }
}
