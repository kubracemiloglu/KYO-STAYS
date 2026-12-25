using MongoDB.Driver;
using MYAcademy_AirbnbProject.Entities;
using Stayholm.Infrastructure;
using Stayholm.Services.Abstract;
namespace Stayholm.Services.Concrete;
public sealed class CancellationService(MongoContext db,IBookingService booking,INotificationService? notifications=null) : ICancellationService
{
    private IMongoCollection<Cancellation> Requests=>db.Collection<Cancellation>(db.Settings.CancellationCollectionName);
    public Task<List<Cancellation>> ListAsync()=>Requests.Find(FilterDefinition<Cancellation>.Empty).SortByDescending(x=>x.CreatedDate).Limit(1000).ToListAsync();
    public Task<List<Refund>> RefundsAsync()=>db.Collection<Refund>(db.Settings.RefundCollectionName).Find(FilterDefinition<Refund>.Empty).SortByDescending(x=>x.CreatedDate).Limit(1000).ToListAsync();
    public async Task UpdateRefundAsync(string id,bool simulate)
    {
        db.EnsureWritable();
        await db.Collection<Refund>(db.Settings.RefundCollectionName).UpdateOneAsync(x=>x.RefundId==id && x.Status=="Pending",Builders<Refund>.Update.Set(x=>x.Status,simulate?"Simulated":"Rejected"));
        if(notifications!=null){var refund=await db.Collection<Refund>(db.Settings.RefundCollectionName).Find(x=>x.RefundId==id).FirstOrDefaultAsync();if(refund!=null){var reservation=await booking.FindAsync(refund.ReservationId);if(reservation!=null)await notifications.PublishAsync("refund:"+id+":"+refund.Status,reservation.AppUserId,"RefundNotification","/Member/Cancellations",refund.Status);}}
    }
    public async Task RequestAsync(string reservationId,string reason,string actorId,bool admin)
    {
        MemberSecurity.Id(reservationId);
        db.EnsureWritable();
        var reservation=await booking.FindAsync(reservationId)??throw new DomainException("NotFound");
        if(!admin && reservation.AppUserId!=actorId)throw new DomainException("AccessDenied");
        if(reservation.Status is "Completed" or "Cancelled" || reservation.CheckInDate.Date<=BookingRules.TokyoToday)throw new DomainException("InvalidTransition");
        if(string.IsNullOrWhiteSpace(reason)||reason.Length>1000)throw new DomainException("InvalidReason");
        var item=new Cancellation{CancellationId=reservationId,ReservationId=reservationId,RequestedBy=actorId,Reason=reason.Trim(),
            RefundAmount=BookingRules.Refund(reservation.TotalPrice,reservation.CheckInDate,BookingRules.TokyoToday),
            History=[new StatusHistoryEntry{Status="Pending",ActorId=actorId}]};
        try{await Requests.InsertOneAsync(item);}catch(MongoWriteException ex)when(ex.WriteError.Category==ServerErrorCategory.DuplicateKey){throw new DomainException("RequestExists");}
        await NotifyAsync(item);
    }
    public async Task DecideAsync(string id,bool approve,string actorId)
    {
        db.EnsureWritable();
        var request=await Requests.Find(x=>x.CancellationId==id).FirstOrDefaultAsync()??throw new DomainException("NotFound");
        if(request.Status is "Approved" or "Rejected"){await NotifyAsync(request);return;}
        // Single-document claim serializes approval/rejection; retries recover an interrupted approval.
        var target=approve?"Approving":"Rejected";
        var claimed=await Requests.UpdateOneAsync(x=>x.CancellationId==id && x.Status=="Pending",Builders<Cancellation>.Update.Set(x=>x.Status,target).Push(x=>x.History,new StatusHistoryEntry{Status=target,ActorId=actorId}));
        if(claimed.ModifiedCount==0 && !(approve && request.Status=="Approving"))throw new DomainException("BookingBusy");
        if(!approve){request.Status="Rejected";await NotifyAsync(request);return;}
        await booking.ChangeStatusAsync(request.ReservationId,"Cancelled",actorId);
        var refund=new Refund{RefundId=id,CancellationId=id,ReservationId=request.ReservationId,Amount=request.RefundAmount};
        await db.Collection<Refund>(db.Settings.RefundCollectionName).UpdateOneAsync(x=>x.RefundId==id,Builders<Refund>.Update.SetOnInsert(x=>x.CancellationId,id).SetOnInsert(x=>x.ReservationId,refund.ReservationId).SetOnInsert(x=>x.Amount,refund.Amount).SetOnInsert(x=>x.Status,"Pending").SetOnInsert(x=>x.CreatedDate,refund.CreatedDate),new UpdateOptions{IsUpsert=true});
        await Requests.UpdateOneAsync(x=>x.CancellationId==id && x.Status=="Approving",Builders<Cancellation>.Update.Set(x=>x.Status,"Approved").Push(x=>x.History,new StatusHistoryEntry{Status="Approved",ActorId=actorId}));
        request.Status="Approved";await NotifyAsync(request);
    }
    private async Task NotifyAsync(Cancellation request)
    {
        if(notifications==null)return;var reservation=await booking.FindAsync(request.ReservationId);
        if(reservation!=null)await notifications.PublishAsync("cancellation:"+request.CancellationId+":"+request.Status,reservation.AppUserId,"CancellationNotification","/Member/Cancellations",request.Status);
    }
}

