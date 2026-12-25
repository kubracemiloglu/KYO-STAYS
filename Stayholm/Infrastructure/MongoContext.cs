using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Stayholm.Settings;
namespace Stayholm.Infrastructure;
public sealed class MongoContext
{
    public DatabaseSettings Settings { get; }
    public IMongoClient Client { get; }
    public IMongoDatabase Database { get; }
    public MongoContext(IOptions<DatabaseSettings> options)
    {
        Settings = options.Value;
        var configuration = MongoClientSettings.FromConnectionString(Settings.ConnectionString);
        configuration.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
        Client = new MongoClient(configuration);
        Database = Client.GetDatabase(Settings.DatabaseName);
    }
    public IMongoCollection<T> Collection<T>(string name) => Database.GetCollection<T>(name);
    public void EnsureWritable() => DatabaseSafety.EnsureWritable(Settings.DatabaseName);
}
public static class DatabaseSafety
{
    public static void EnsureWritable(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name is "admin" or "local" or "config")
            throw new DomainException("InvalidDatabase");
    }
}

