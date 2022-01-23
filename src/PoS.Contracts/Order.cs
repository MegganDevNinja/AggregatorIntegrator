using System.Collections.Generic;

namespace PoS.Contracts
{
    public class Order
    {
        public string PoSOrderId { get; set; }
        public string AggregatorOrderId { get; set; }
        public IEnumerable<string> Items { get; set; }
    }
}
