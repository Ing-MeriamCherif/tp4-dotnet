using Cinema.Models;

namespace Cinema.Repositories;

public interface IReviewRepository
{
    Task<List<Review>> GetByMovieAsync(int movieId);
    Task AddAsync(Review review);
    Task<double?> AverageRatingAsync(int movieId);
}
