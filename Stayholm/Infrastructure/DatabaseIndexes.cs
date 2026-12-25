using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
namespace Stayholm.Infrastructure;
public static class DatabaseIndexes
{
    // Explicit initialization only. No schema/index writes run at startup.
    public static async Task InitializeAsync(MongoContext db)
    {
        db.EnsureWritable();
        await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Indexes.CreateOneAsync(new CreateIndexModel<AppUser>(Builders<AppUser>.IndexKeys.Ascending(x=>x.Email),new CreateIndexOptions{Unique=true,Name="Email_unique"}));
        await db.Collection<House>(db.Settings.HouseCollectionName).Indexes.CreateOneAsync(new CreateIndexModel<House>(Builders<House>.IndexKeys.Ascending(x=>x.IsActive).Ascending(x=>x.CategoryId).Ascending(x=>x.PricePerNight)));
        await db.Collection<Reservation>(db.Settings.ReservationCollectionName).Indexes.CreateManyAsync([
            new CreateIndexModel<Reservation>(Builders<Reservation>.IndexKeys.Ascending(x=>x.HouseId).Ascending(x=>x.Status).Ascending(x=>x.CheckInDate).Ascending(x=>x.CheckOutDate)),
            new CreateIndexModel<Reservation>(Builders<Reservation>.IndexKeys.Ascending(x=>x.AppUserId).Descending(x=>x.CreatedDate))]);
        await db.Collection<Review>(db.Settings.ReviewCollectionName).Indexes.CreateOneAsync(new CreateIndexModel<Review>(Builders<Review>.IndexKeys.Ascending(x=>x.HouseId).Ascending(x=>x.Status)));
    }
}

