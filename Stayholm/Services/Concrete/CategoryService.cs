using Stayholm.Infrastructure;
using AutoMapper;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Stayholm.Dtos.CategoryDtos;
using Stayholm.Entities;
using Stayholm.Services.Abstract;
using Stayholm.Settings;

namespace Stayholm.Services.Concrete
{
    public partial class CategoryService : ICategoryService
    {
        private readonly IMongoCollection<Category> _categoryCollection;
        private readonly IMapper _mapper;
        private readonly MongoContext _db;

        public CategoryService(IMapper mapper, IOptions<DatabaseSettings> mongoDbSetting, MongoContext db)
        {
            _db = db;
            var mongoClient = db.Client;
            var mongoDatabase = mongoClient.GetDatabase(mongoDbSetting.Value.DatabaseName);
            _categoryCollection = mongoDatabase.GetCollection<Category>(mongoDbSetting.Value.CategoryCollectionName);
            _mapper = mapper;
        }

        public async Task CreateCategoryAsync(CreateCategoryDto createCategoryDto)
        {
            _db.EnsureWritable();
            ValidateCategory(createCategoryDto.CategoryName, createCategoryDto.CategoryIcon);
            if(!SafeImage.IsAllowed(createCategoryDto.ImageUrl))throw new DomainException("InvalidImage");
            var value = _mapper.Map<Category>(createCategoryDto);
            await _categoryCollection.InsertOneAsync(value);

        }

        public async Task DeleteCategoryAsync(string id)
        {
            _db.EnsureWritable();
            if (await _db.Collection<MYAcademy_AirbnbProject.Entities.House>(_db.Settings.HouseCollectionName).Find(x => x.CategoryId == id).AnyAsync()) throw new DomainException("CategoryInUse");
            await _categoryCollection.DeleteOneAsync(x => x.CategoryId == id);
        }

        public async Task<List<ResultCategoryDto>> GetAllCategoriesAsync()
        {
            var values = await _categoryCollection.Find(x => true).ToListAsync();
            return _mapper.Map<List<ResultCategoryDto>>(values);
        }

        public async Task<GetByIdCategoryDto> GetCategoryByIdAsync(string id)
        {
            var value = await _categoryCollection.Find(x => x.CategoryId == id).FirstOrDefaultAsync();
            return _mapper.Map<GetByIdCategoryDto>(value);
        }

        public async Task UpdateCategoryAsync(UpdateCategoryDto updateCategoryDto)
        {
            _db.EnsureWritable();
            var value = _mapper.Map<Category>(updateCategoryDto);
            ValidateCategory(value.CategoryName, value.CategoryIcon);
            if(!SafeImage.IsAllowed(value.ImageUrl))throw new DomainException("InvalidImage");
            await _categoryCollection.UpdateOneAsync(x => x.CategoryId == value.CategoryId, Builders<Category>.Update.Set(x => x.CategoryName, value.CategoryName).Set(x => x.CategoryIcon, value.CategoryIcon).Set(x => x.IsActive, value.IsActive).Set(x => x.ImageUrl,value.ImageUrl).Set(x => x.SortOrder,value.SortOrder).Set(x => x.LocalizedNames,value.LocalizedNames));
        }
    }
}
