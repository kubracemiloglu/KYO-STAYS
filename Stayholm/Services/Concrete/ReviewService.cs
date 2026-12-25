using Stayholm.Infrastructure;
using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using MYAcademy_StayholmProject.Services.Abstract;
using Stayholm.Dtos.ReviewDtos;
using Stayholm.Entities;
using Stayholm.Services.Abstract;
using Stayholm.Settings;

namespace Stayholm.Services.Concrete
{
    public partial class ReviewService : IReviewService
    {
        private readonly IMongoCollection<Review> _reviewCollection;
        private readonly IMapper _mapper;
        private readonly MongoContext _db;

        public ReviewService(IMapper mapper, IOptions<DatabaseSettings> mongoDbSetting, MongoContext db)
        {
            _db = db;
            var mongoClient = db.Client;
            var mongoDatabase = mongoClient.GetDatabase(mongoDbSetting.Value.DatabaseName);
            _reviewCollection = mongoDatabase.GetCollection<Review>(mongoDbSetting.Value.ReviewCollectionName);
            _mapper = mapper;
        }
        public async Task CreateReviewAsync(CreateReviewDto createReviewDto)
        {
            _db.EnsureWritable();
            var value = _mapper.Map<Review>(createReviewDto);
            value.ReviewId = MongoDB.Bson.ObjectId.GenerateNewId().ToString();
            await ValidateReview(value);
            await _reviewCollection.Indexes.CreateOneAsync(new CreateIndexModel<Review>(Builders<Review>.IndexKeys.Ascending(x=>x.ReservationId),new CreateIndexOptions{Unique=true,Name="Reservation_review_unique"}));
            value.CreatedDate = DateTime.UtcNow;
            value.Status = "Pending";
            await _reviewCollection.InsertOneAsync(value);
        }

        public async Task DeleteReviewAsync(string id)
        {
            _db.EnsureWritable();
            await _reviewCollection.DeleteOneAsync(x => x.ReviewId == id);
        }

        public async Task<List<ResultReviewDto>> GetAllReviewsAsync()
        {
            var values = await _reviewCollection.Find(x => true).ToListAsync();
            return _mapper.Map<List<ResultReviewDto>>(values);
        }

        public async Task<GetByIdReviewDto> GetByIdReviewAsync(string id)
        {
            var value = await _reviewCollection.Find(x => x.ReviewId == id).FirstOrDefaultAsync();
            return _mapper.Map<GetByIdReviewDto>(value);
        }

        public async Task UpdateReviewAsync(UpdateReviewDto updateReviewDto)
        {
            _db.EnsureWritable();
            var value = _mapper.Map<Review>(updateReviewDto);
            await ValidateReview(value);
            await _reviewCollection.UpdateOneAsync(x => x.ReviewId == value.ReviewId, Builders<Review>.Update.Set(x=>x.Comment,value.Comment).Set(x=>x.Rating,value.Rating));
        }
    }
}

