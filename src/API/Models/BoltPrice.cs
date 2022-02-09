namespace API.Models
{
    public class BoltPrice
    {
        public int value { get; set; }
        public string currency { get; set; }
        public int? discount_percent { get; set; }
    }
}
