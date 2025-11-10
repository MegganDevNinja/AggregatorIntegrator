namespace UberEats.Order
{
    public class DenyRequest
    {
        public Reason reason { get; set; } = default!;

		public class Reason
        {
            public string explanation { get; set; } = default!;
			public string code { get; set; } = default!;
			public string[] out_of_stock_items { get; set; } = default!;
			public string[] invalid_items { get; set; } = default!;
		}
    }
}
