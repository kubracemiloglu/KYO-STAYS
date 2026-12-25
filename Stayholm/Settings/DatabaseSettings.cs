namespace Stayholm.Settings
{
    public class DatabaseSettings
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
        public string HouseCollectionName { get; set; } = string.Empty;
        public string CategoryCollectionName { get; set; } = string.Empty;
        public string ReviewCollectionName { get; set; } = string.Empty;

        public string AppUserCollectionName { get; set; } = string.Empty;

        public string ReservationCollectionName { get; set; } = string.Empty;

        public string CancellationCollectionName { get; set; } = "Cancellations";
        public string RefundCollectionName { get; set; } = "Refunds";
        public string ActivityLogCollectionName { get; set; } = "ActivityLogs";
    }
}
