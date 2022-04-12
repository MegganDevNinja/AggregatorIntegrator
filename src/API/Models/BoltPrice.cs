namespace API.Models
{
    public class BoltPrice
    {
        public decimal value { get; set; }
        public string currency { get; set; } = default!;
		public int? discount_percent { get; set; }
    }
}
