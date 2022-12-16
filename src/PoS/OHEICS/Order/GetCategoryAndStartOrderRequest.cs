using System;

namespace PoS.OHEICS.Order
{
    internal class GetCategoryAndStartOrderRequest
    {
        public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
        {
			public object Context = null;
            public int FulfillmentTimeType { get; set; }
            public int OrderClass { get; set; }
            public DateTime OrderTime { get; set; }
            public object RemoveEmptyCategory { get; set; } = default!;
			public int StoreId { get; set; } = default!;
			public int CurrentMenuId = 0;
		}
    }
}
