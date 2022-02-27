using System;

namespace PoS.OHEICS.Order
{
    public class GetMenuAndStartOrderRequest
    {
        public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
        {
            public object Context { get; set; } = default!;
			public int CurrentMenuId { get; set; }
            public int FulfillmentTimeType { get; set; }
            public int OrderClass { get; set; }
            public DateTime OrderTime { get; set; }
            public object RemoveEmptyCategory { get; set; } = default!;
			public string StoreId { get; set; } = default!;
		}
    }
}
