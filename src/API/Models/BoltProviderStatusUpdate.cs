namespace API.Models
{
    public class BoltProviderStatusUpdate
    {
        public string provider_id { get; set; }
        public BoltProviderStatus new_status { get; set; }
    }

    public enum BoltProviderStatus
    {
        active,
        inactive
    }
}
