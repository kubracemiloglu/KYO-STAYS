using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Dtos.ReservationDtos;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
using Stayholm.Settings;
using System.Security.Cryptography;
namespace Stayholm.Services.Concrete;

// Phase 1: authoritative, single-document calendar; no transaction or process-local lock.
public sealed class BookingService(MongoContext db, IOptions<ReservationOptions> options, TimeProvider clock, INotificationService? notifications = null) : IBookingService
{
    private IMongoCollection<BookingCalendar> Calendars => db.Collection<BookingCalendar>(options.Value.CalendarCollectionName).WithWriteConcern(WriteConcern.W1.With(journal:true));
    private IMongoCollection<Reservation> Reservations => db.Collection<Reservation>(db.Settings.ReservationCollectionName);
    private DateTime Now => clock.GetUtcNow().UtcDateTime;
    private static bool Blocks(BookingSlot entry, DateTime now) => entry.Reservation is { Status: not "Cancelled" } || (entry.Reservation == null && entry.Hold.ExpiresAtUtc > now);
    private async Task<BookingCalendar> ReadAsync(string houseId)
    {
        var calendar = await Calendars.Find(x => x.HouseId == houseId).FirstOrDefaultAsync();
        if (calendar != null) return calendar;
        try { await Calendars.InsertOneAsync(new BookingCalendar { HouseId = houseId }); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey) { }
        return await Calendars.Find(x => x.HouseId == houseId).FirstAsync();
    }
    private async Task<bool> SaveAsync(BookingCalendar calendar)
    {
        var version = calendar.Version++;
        var result = await Calendars.ReplaceOneAsync(x => x.HouseId == calendar.HouseId && x.Version == version, calendar);
        return result.ModifiedCount == 1;
    }
    public async Task<ReservationHold> HoldAsync(CreateReservationDto request, string actorId)
    {
        db.EnsureWritable();
        if (request.AppUserId != actorId || !ObjectId.TryParse(request.HouseId, out _) || !ObjectId.TryParse(actorId, out _)) throw new DomainException("InvalidReference");
        var house = await db.Collection<House>(db.Settings.HouseCollectionName).Find(x => x.HouseId == request.HouseId && x.IsActive && x.PublicationStatus == "Published").FirstOrDefaultAsync();
        var user = await db.Collection<AppUser>(db.Settings.AppUserCollectionName).Find(x => x.AppUserId == actorId && x.IsActive).Project(x => x.AppUserId).FirstOrDefaultAsync();
        if (house == null || user == null) throw new DomainException("InvalidReference");
        var total = BookingRules.Calculate(request.CheckInDate, request.CheckOutDate, request.GuestCount, house.GuestCapacity, house.PricePerNight,
            TimeZoneInfo.ConvertTimeFromUtc(Now, TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo")).Date);
        var hold = new ReservationHold { HoldId = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)), HouseId = house.HouseId,
            AppUserId = actorId, CheckIn = request.CheckInDate.Date, CheckOut = request.CheckOutDate.Date, Guests = request.GuestCount,
            PricePerNight = house.PricePerNight, TotalPrice = total, ExpiresAtUtc = Now.AddMinutes(options.Value.HoldMinutes) };
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var calendar = await ReadAsync(house.HouseId);
            calendar.Entries.RemoveAll(e => e.Reservation == null && e.Hold.ExpiresAtUtc <= Now);
            if (calendar.Entries.Any(e => Blocks(e, Now) && BookingRules.Overlaps(hold.CheckIn, hold.CheckOut, e.Hold.CheckIn, e.Hold.CheckOut))) throw new DomainException("DatesUnavailable");
            if (calendar.Entries.Count >= 1000) throw new DomainException("CalendarCapacity");
            calendar.Entries.Add(new BookingSlot { Hold = hold });
            if (await SaveAsync(calendar)) return hold;
        }
        throw new DomainException("BookingBusy");
    }
    public async Task<Reservation> CommitAsync(string houseId, string holdId, string actorId)
    {
        db.EnsureWritable();
        if(!ObjectId.TryParse(houseId,out _) || string.IsNullOrWhiteSpace(holdId) || holdId.Length!=64)throw new DomainException("InvalidReference");
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var calendar = await Calendars.Find(x => x.HouseId == houseId).FirstOrDefaultAsync() ?? throw new DomainException("HoldExpired");
            var slot = calendar.Entries.SingleOrDefault(e => e.Hold.HoldId == holdId && e.Hold.AppUserId == actorId) ?? throw new DomainException("HoldExpired");
            if (slot.Reservation != null) { await ProjectAsync(slot.Reservation); return slot.Reservation; }
            if (slot.Hold.ExpiresAtUtc <= Now) throw new DomainException("HoldExpired");
            var id = ObjectId.GenerateNewId().ToString();
            slot.Reservation = new Reservation { ReservationId = id, HouseId = houseId, AppUserId = actorId, CheckInDate = slot.Hold.CheckIn, CheckOutDate = slot.Hold.CheckOut,
                GuestCount = slot.Hold.Guests, PricePerNight = slot.Hold.PricePerNight, TotalPrice = slot.Hold.TotalPrice, Status = "Pending", Currency = "JPY",
                CreatedDate = Now, ReservationCode = "KYO-" + id.ToUpperInvariant(), ProjectionRevision = 1,
                StatusHistory = [new StatusHistoryEntry { Status = "Pending", ActorId = actorId, AtUtc = Now }] };
            if (!await SaveAsync(calendar)) continue;
            await ProjectAsync(slot.Reservation);
            return slot.Reservation;
        }
        throw new DomainException("BookingBusy");
    }
    public async Task ChangeStatusAsync(string reservationId, string status, string actorId)
    {
        db.EnsureWritable();
        status = BookingRules.NormalizeStatus(status);
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var calendar = await Calendars.Find(x => x.Entries.Any(e => e.Reservation != null && e.Reservation.ReservationId == reservationId)).FirstOrDefaultAsync() ?? throw new DomainException("ReservationNotManaged");
            var reservation = calendar.Entries.Single(e => e.Reservation?.ReservationId == reservationId).Reservation!;
            if (reservation.Status == status) { await ProjectAsync(reservation); return; }
            if (!BookingRules.CanTransition(reservation.Status, status)) throw new DomainException("InvalidTransition");
            if (status == "Completed" && reservation.CheckOutDate.Date > BookingRules.TokyoToday) throw new DomainException("InvalidTransition");
            reservation.Status = status;
            reservation.ProjectionRevision++;
            reservation.StatusHistory.Add(new StatusHistoryEntry { Status = status, ActorId = actorId, AtUtc = Now });
            if (!await SaveAsync(calendar)) continue;
            await ProjectAsync(reservation);
            return;
        }
        throw new DomainException("BookingBusy");
    }
    public async Task<Reservation?> FindAsync(string id)
    {
        var calendar = await Calendars.Find(x => x.Entries.Any(e => e.Reservation != null && e.Reservation.ReservationId == id)).FirstOrDefaultAsync();
        return calendar?.Entries.First(e => e.Reservation?.ReservationId == id).Reservation;
    }
    public async Task<bool> IsAvailableAsync(string houseId, DateTime checkIn, DateTime checkOut)
    {
        var calendar = await Calendars.Find(x => x.HouseId == houseId).FirstOrDefaultAsync();
        return calendar == null || !calendar.Entries.Any(e => Blocks(e, Now) && BookingRules.Overlaps(checkIn, checkOut, e.Hold.CheckIn, e.Hold.CheckOut));
    }
    private async Task ProjectAsync(Reservation reservation)
    {
        await WriteProjectionAsync(reservation);
        if(notifications!=null)await notifications.PublishAsync("booking:"+reservation.ReservationId+":"+reservation.ProjectionRevision,reservation.AppUserId,"BookingNotification","/Member/Trip/"+reservation.ReservationId,reservation.Status);
    }
    private async Task WriteProjectionAsync(Reservation reservation)
    {
        // A stale projection must never overwrite a newer status (monotonic revision).
        var filter = Builders<Reservation>.Filter.Eq(x => x.ReservationId, reservation.ReservationId) &
            (Builders<Reservation>.Filter.Lt(x => x.ProjectionRevision, reservation.ProjectionRevision) | Builders<Reservation>.Filter.Exists("ProjectionRevision", false));
        if ((await Reservations.ReplaceOneAsync(filter, reservation)).MatchedCount != 0) return;
        if (await Reservations.Find(x => x.ReservationId == reservation.ReservationId).AnyAsync()) return;
        try { await Reservations.InsertOneAsync(reservation); }
        catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
        { await Reservations.ReplaceOneAsync(filter, reservation); }
    }
    public async Task ReconcileAsync(CancellationToken cancellationToken = default)
    {
        db.EnsureWritable();
        using var cursor = await Calendars.FindAsync(FilterDefinition<BookingCalendar>.Empty, cancellationToken: cancellationToken);
        while (await cursor.MoveNextAsync(cancellationToken))
        {
            foreach (var batch in cursor.Current.SelectMany(c => c.Entries).Select(e => e.Reservation).OfType<Reservation>().Chunk(500))
            {
                var revisions = (await Reservations.Find(Builders<Reservation>.Filter.In(x => x.ReservationId, batch.Select(r => r.ReservationId)))
                    .Project(x => new { x.ReservationId, x.ProjectionRevision }).ToListAsync(cancellationToken))
                    .ToDictionary(x => x.ReservationId, x => x.ProjectionRevision);
                static string Key(Reservation r) => $"{r.AppUserId}:booking:{r.ReservationId}:{r.ProjectionRevision}";
                var sent = notifications is NotificationService service
                    ? await service.ExistingAsync(batch.Select(Key).ToArray(), cancellationToken) : null;
                foreach (var r in batch)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (revisions.TryGetValue(r.ReservationId, out var revision) && revision >= r.ProjectionRevision &&
                        (revision > r.ProjectionRevision || notifications == null || sent?.Contains(Key(r)) == true)) continue;
                    await ProjectAsync(r);
                }
            }
        }
    }
}
public sealed class BookingReconciliationWorker(IServiceScopeFactory scopes, ILogger<BookingReconciliationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try { using var scope = scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<IBookingService>().ReconcileAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { logger.LogError("Booking reconciliation failed: {FailureType}", ex.GetType().Name); }
        }
    }
}

