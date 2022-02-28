using System.Collections.Generic;

namespace PoS.Contracts
{
    public record Order
    {
        public string PoSOrderId { get; set; } = default!;
		public string AggregatorOrderId { get; set; } = default!;
		public IReadOnlyList<Item> Items { get; set; } = default!;
		public string StoreId { get; set; } = default!;

		public record Item
        {
            public int ProductId { get; set; }

            public int Quantity { get; set; }
            
        }
    }
}
