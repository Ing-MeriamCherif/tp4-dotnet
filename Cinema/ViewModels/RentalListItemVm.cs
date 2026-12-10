namespace Cinema.ViewModels;

public record RentalListItemVm(int RentalId, int MovieId, string MovieTitle, string CustomerName, DateTime RentedAt);
