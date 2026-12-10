using Cinema.Models;
using Cinema.Services;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace Cinema.Repositories;

public class ReviewRepository : IReviewRepository
{
    private readonly IMongoCollection<Review> _reviews;

    public ReviewRepository(IMongoClient client, IOptions<MongoDbSettings> options)
    {
        var settings = options.Value;
        _reviews = client.GetDatabase(settings.DatabaseName).GetCollection<Review>(settings.ReviewsCollection);
        _reviews.Indexes.CreateOne(new CreateIndexModel<Review>(Builders<Review>.IndexKeys.Ascending(r => r.MovieId)));
    }

    public Task<List<Review>> GetByMovieAsync(int movieId) =>
        _reviews.Find(r => r.MovieId == movieId).SortByDescending(r => r.CreatedAt).ToListAsync();

    public Task AddAsync(Review review) => _reviews.InsertOneAsync(review);

    public async Task<double?> AverageRatingAsync(int movieId)
    {
        var result = await _reviews.Aggregate()
            .Match(r => r.MovieId == movieId)
            .Group(r => r.MovieId, g => new { Avg = g.Average(x => x.Rating) })
            .FirstOrDefaultAsync();
        return result?.Avg;
    }
}
