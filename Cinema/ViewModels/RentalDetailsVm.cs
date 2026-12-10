namespace Cinema.ViewModels;

public record RentalDetailsVm(int RentalId, int MovieId, string MovieTitle, string? GenreName,
                              int CustomerId, string CustomerName, string? CustomerEmail, DateTime RentedAt);
