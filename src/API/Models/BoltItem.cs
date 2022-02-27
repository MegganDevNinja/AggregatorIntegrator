namespace API.Models
{
    public class BoltItem
    {
        public string name { get; set; } = default!;
		public string sku { get; set; } = default!;
		public int qty { get; set; }
        public BoltPrice unit_item_price { get; set; } = default!;
		public BoltOption[] options { get; set; } = default!;
		public BoltPrice total_item_price { get; set; } = default!;
		public string? user_note { get; set; }
    }
}
