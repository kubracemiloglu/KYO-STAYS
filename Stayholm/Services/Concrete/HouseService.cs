using Stayholm.Infrastructure;
using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.HouseDtos;
using Stayholm.Services.Abstract;
using Stayholm.Settings;

namespace Stayholm.Services.Concrete
{
    public partial class HouseService : IHouseService
    {
        private readonly IMongoCollection<House> _houseCollection;
        private readonly IMapper _mapper;
        private readonly MongoContext _db;
        private readonly string _calendarCollection;
        private readonly PhaseTwoOptions _phaseTwo;
        public HouseService(IMapper mapper, IOptions<DatabaseSettings> mongoDbSetting, MongoContext db, IOptions<PhaseTwoOptions>? phaseTwo = null, IOptions<ReservationOptions>? reservation = null)
        {
            _phaseTwo = phaseTwo?.Value ?? new PhaseTwoOptions();
            _db = db;
            _calendarCollection = (reservation?.Value ?? new ReservationOptions()).CalendarCollectionName;
            var mongoClient = db.Client;
            var mongoDatabase = mongoClient.GetDatabase(mongoDbSetting.Value.DatabaseName);
            _houseCollection = mongoDatabase.GetCollection<House>(mongoDbSetting.Value.HouseCollectionName);
            _mapper = mapper;
        }
        public async Task CreateHouseAsync(CreateHouseDto createHouseDto)
        {
            _db.EnsureWritable();
            var value = _mapper.Map<House>(createHouseDto);
            await ValidateHouse(value);
            value.CreatedDate = DateTime.UtcNow;
            value.Rating = 0;
            value.ReviewCount = 0;
            await _houseCollection.InsertOneAsync(value);
        }

        public async Task DeleteHouseAsync(string id)
        {
            _db.EnsureWritable();
            if (await _db.Collection<MYAcademy_AirbnbProject.Entities.Reservation>(_db.Settings.ReservationCollectionName).Find(x => x.HouseId == id).AnyAsync() || await _db.Collection<MYAcademy_AirbnbProject.Entities.BookingCalendar>(_calendarCollection).Find(x => x.HouseId == id).AnyAsync()) throw new DomainException("HouseInUse");
            await _houseCollection.DeleteOneAsync(x => x.HouseId == id);
        }

        public async Task<List<ResultHouseDto>> GetAllHousesAsync()
        {
            var values = await _houseCollection.Find(x => true).ToListAsync();
            return _mapper.Map<List<ResultHouseDto>>(values);
        }

        public async Task<GetByIdHouseDto> GetHouseByIdAsync(string id)
        {
            var value = await _houseCollection.Find(x => x.HouseId == id).FirstOrDefaultAsync();
            return _mapper.Map<GetByIdHouseDto>(value);
        }

        public async Task UpdateHouseAsync(UpdateHouseDto updateHouseDto)
        {
            _db.EnsureWritable();
            var value = _mapper.Map<House>(updateHouseDto);
            await ValidateHouse(value);
            await _houseCollection.UpdateOneAsync(x => x.HouseId == value.HouseId, Builders<House>.Update.Set(x=>x.Title,value.Title).Set(x=>x.Description,value.Description).Set(x=>x.City,value.City).Set(x=>x.District,value.District).Set(x=>x.CategoryId,value.CategoryId).Set(x=>x.PricePerNight,value.PricePerNight).Set(x=>x.GuestCapacity,value.GuestCapacity).Set(x=>x.BedroomCount,value.BedroomCount).Set(x=>x.BathroomCount,value.BathroomCount).Set(x=>x.Amenities,value.Amenities).Set(x=>x.ImageUrls,value.ImageUrls).Set(x=>x.IsFeatured,value.IsFeatured).Set(x=>x.IsActive,value.IsActive).Set(x=>x.DistrictId,value.DistrictId).Set(x=>x.AmenityIds,value.AmenityIds).Set(x=>x.PublicationStatus,value.PublicationStatus).Set(x=>x.LocalizedTitles,value.LocalizedTitles).Set(x=>x.LocalizedDescriptions,value.LocalizedDescriptions));
        }
    }
}
