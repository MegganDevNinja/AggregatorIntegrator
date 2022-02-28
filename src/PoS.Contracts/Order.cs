using System.Collections.Generic;

namespace PoS.Contracts
{
    public record Order
    {
        public string PoSOrderId { get; set; }
        public string AggregatorOrderId { get; set; }
        public IReadOnlyList<Item> Items { get; set; }
        public string StoreId { get; set; }

        public record Item
        {
            public int ProductId { get; set; }

            public int Quantity { get; set; }
            
        }
    }
}