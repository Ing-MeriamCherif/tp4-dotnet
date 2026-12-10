using Cinema.Models;
using Cinema.ViewModels;

namespace Cinema.Services;

public interface IRentalService
{
    Task<ServiceResult> RentAsync(int movieId, int customerId);
    Task<ServiceResult> RentForUserAsync(string userId, int movieId);
    Task<List<RentalHistoryItemVm>> GetMyRentalsAsync(string userId);
    Task<ServiceResult> ReturnForUserAsync(int rentalId, string userId);
    Task<RentalDetailsVm?> GetDetailsForUserAsync(int rentalId, string userId, bool isAdmin);
    Task<ServiceResult> ReturnAsync(int rentalId);
    Task<List<RentalListItemVm>> GetAllAsync();

    Task<List<RentalHistoryItemVm>> GetRentalHistoryAsync(int customerId);
    Task<List<RentalHistoryItemVm>> GetLastRentalsAsync(int customerId, int n);
    Task<List<MostRentedMovieVm>> GetMostRentedMoviesAsync(int top);
    Task<List<Movie>> GetNeverRentedMoviesAsync();
    Task<double> GetAverageRentalsPerCustomerAsync();
}
