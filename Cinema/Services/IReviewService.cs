using Cinema.Models;

namespace Cinema.Services;

public interface IReviewService
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task<double?> AverageRatingAsync(int movieId);
    Task AddAsync(Review review);
}
