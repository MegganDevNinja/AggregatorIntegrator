using System;

namespace PoS.OHEICS.Order
{
    public class GetMenuAndStartOrderRequest
    {
        public Session session { get; set; }
        public RequestBody request { get; set; }

        public class RequestBody
        {
            public object Context { get; set; }
            public int CurrentMenuId { get; set; }
            public int FulfillmentTimeType { get; set; }
            public int OrderClass { get; set; }
            public DateTime OrderTime { get; set; }
            public object RemoveEmptyCategory { get; set; }
            public string StoreId { get; set; }
        }
    }
}
