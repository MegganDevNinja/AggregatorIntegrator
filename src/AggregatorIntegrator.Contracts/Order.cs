using System;
using System.Collections.Generic;

namespace AggregatorIntegrator.Contracts
{
    public class Order
    {
        public string Id { get; set; }

        public string OrderType { get; set; } // Delivery or Collection

        public string Notes { get; set; }

        public string StoreId { get; set; }

        public List<Item> Items { get; set; }

        public decimal Total { get; set; }

        public Uri AggregatorEndpoint { get; set; }

        public string Status { get; set; }

        public class Item
        {
            public string Sku { get; set; }

            public decimal Price { get; set; }

            public int Quantity { get; set; }
        }
    }
}
