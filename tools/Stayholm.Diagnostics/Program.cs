using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.Json;

// Read-only audit: never output document values or credentials.
var config = JsonDocument.Parse(File.ReadAllText("Stayholm/appsettings.json"));
var section = config.RootElement.GetProperty("DatabaseSettingsKey");
var connectionString = Environment.GetEnvironmentVariable("DatabaseSettingsKey__ConnectionString") ?? section.GetProperty("ConnectionString").GetString()!;
var settings = MongoClientSettings.FromConnectionString(connectionString);
settings.ServerSelectionTimeout = TimeSpan.FromSeconds(6);
var client = new MongoClient(settings);
try
{
    if (args.Contains("--bootstrap-admin"))
    {
        var email=Environment.GetEnvironmentVariable("KYO_BOOTSTRAP_EMAIL");
        var password=Environment.GetEnvironmentVariable("KYO_BOOTSTRAP_PASSWORD");
        if(string.IsNullOrWhiteSpace(email)||string.IsNullOrWhiteSpace(password)||password.Length<12)throw new InvalidOperationException("Set bootstrap email and a password of at least 12 characters in environment variables.");
        var values=new Stayholm.Settings.DatabaseSettings{ConnectionString=connectionString,DatabaseName=Environment.GetEnvironmentVariable("DatabaseSettingsKey__DatabaseName")??section.GetProperty("DatabaseName").GetString()!,AppUserCollectionName=section.GetProperty("AppUserCollectionName").GetString()!,CategoryCollectionName="Categories",HouseCollectionName="Houses",ReviewCollectionName="Reviews",ReservationCollectionName="Reservations"};
        var bootstrapDb=new Stayholm.Infrastructure.MongoContext(Microsoft.Extensions.Options.Options.Create(values));
        if(await bootstrapDb.Collection<MYAcademy_AirbnbProject.Entities.AppUser>(values.AppUserCollectionName).Find(x=>x.Role=="Admin").AnyAsync())throw new InvalidOperationException("An administrator already exists; bootstrap refused.");
        await Stayholm.Infrastructure.DatabaseIndexes.InitializeAsync(bootstrapDb);
        var accounts=new Stayholm.Services.Concrete.AccountService(bootstrapDb,new Microsoft.AspNetCore.Identity.PasswordHasher<MYAcademy_AirbnbProject.Entities.AppUser>());
        await accounts.SaveAsync(new Stayholm.Models.UserEditModel{Name="KYO",Surname="Admin",Email=email,Password=password,Role="Admin",IsActive=true});
        Console.WriteLine("ADMIN_CREATED (credentials are not printed)");
        return;
    }
    if (args.Contains("--backup"))
    {
        var folder = Path.Combine("artifacts", "database-backup", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);
        var source = client.GetDatabase("AirbnbDb");
        using var names = await source.ListCollectionNamesAsync();
        foreach (var name in await names.ToListAsync())
        {
            var collection = source.GetCollection<BsonDocument>(name);
            using var stream = File.Create(Path.Combine(folder, name + ".bson"));
            using var documents = await collection.FindAsync(FilterDefinition<BsonDocument>.Empty);
            long count = 0;
            while (await documents.MoveNextAsync()) foreach (var document in documents.Current) { var bytes = document.ToBson(); await stream.WriteAsync(bytes); count++; }
            using var indexes = await collection.Indexes.ListAsync();
            await File.WriteAllTextAsync(Path.Combine(folder, name + ".indexes.json"), new BsonArray(await indexes.ToListAsync()).ToJson());
            Console.WriteLine("BACKUP " + name + " " + count);
        }
        using var definitions = await source.ListCollectionsAsync();
        await File.WriteAllTextAsync(Path.Combine(folder, "collections.json"), new BsonArray(await definitions.ToListAsync()).ToJson());
        Console.WriteLine("BACKUP_FOLDER " + folder);
        return;
    }
    if(args.Contains("--verify-backup"))
    {
        var folder=Directory.EnumerateDirectories("artifacts/database-backup").OrderBy(x=>x).First();
        foreach(var file in Directory.EnumerateFiles(folder,"*.bson"))
        {
            var collection=client.GetDatabase("AirbnbDb").GetCollection<BsonDocument>(Path.GetFileNameWithoutExtension(file));
            using var buffer=new MemoryStream();
            foreach(var document in await collection.Find(FilterDefinition<BsonDocument>.Empty).ToListAsync())await buffer.WriteAsync(document.ToBson());
            var expected=System.Security.Cryptography.SHA256.HashData(await File.ReadAllBytesAsync(file));
            var actual=System.Security.Cryptography.SHA256.HashData(buffer.ToArray());
            var matches=expected.SequenceEqual(actual);Console.WriteLine("BACKUP_MATCH "+Path.GetFileNameWithoutExtension(file)+"="+matches);if(!matches)Environment.ExitCode=3;
        }
        return;
    }
    var hello = await client.GetDatabase("admin").RunCommandAsync<BsonDocument>(new BsonDocument("hello", 1));
    Console.WriteLine("DEPLOYMENT: " + (hello.Contains("setName") ? "ReplicaSet" : hello.GetValue("msg", "").AsString == "isdbgrid" ? "Sharded" : "Standalone"));
    var version = await client.GetDatabase("admin").RunCommandAsync<BsonDocument>(new BsonDocument("buildInfo", 1));
    Console.WriteLine("SERVER: " + version["version"]);
    var db = client.GetDatabase(section.GetProperty("DatabaseName").GetString());
    foreach (var name in new[] { "Categories", "Houses", "AppUsers", "Reviews", "Reservations" })
    {
        var collection = db.GetCollection<BsonDocument>(name);
        var documents = await collection.Find(FilterDefinition<BsonDocument>.Empty).Limit(50).ToListAsync();
        Console.WriteLine(name + " COUNT=" + await collection.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty));
        foreach (var field in documents.SelectMany(d => d.Elements).GroupBy(e => e.Name))
            Console.WriteLine("  " + field.Key + ": " + string.Join(",", field.Select(e => e.Value.BsonType).Distinct()));
        using var cursor = await collection.Indexes.ListAsync();
        foreach (var index in await cursor.ToListAsync()) Console.WriteLine("  INDEX " + index["name"] + " " + index["key"]);
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine("DIAGNOSTIC_FAILED: " + (ex is Stayholm.Infrastructure.DomainException domain ? domain.Code : ex is InvalidOperationException ? ex.Message : ex.GetType().Name));
    Environment.ExitCode = 2;
}
