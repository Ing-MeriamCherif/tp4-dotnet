using Cinema.Models;
using Cinema.Repositories;

namespace Cinema.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepository _reviews;

    public ReviewService(IReviewRepository reviews) => _reviews = reviews;

    public Task<List<Review>> GetByMovieAsync(int movieId) => _reviews.GetByMovieAsync(movieId);

    public async Task<double?> AverageRatingAsync(int movieId)
    {
        var avg = await _reviews.AverageRatingAsync(movieId);
        return avg is null ? null : Math.Round(avg.Value, 1);
    }

    public Task AddAsync(Review review)
    {
        review.Rating = Math.Clamp(review.Rating, 1, 5);
        review.Tags = review.Tags.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return _reviews.AddAsync(review);
    }
}
