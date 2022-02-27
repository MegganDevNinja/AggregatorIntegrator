namespace PoS.OHEICS.Order
{
    internal class GetBasketAddProductsRequest
    {
        public Session session { get; set; } = default!;
		public Product[] request { get; set; } = default!;

		public class RequestBody
        {
            public object Context { get; set; } = default!;
			public bool IsDiscountProcessingRequired { get; set; }
            public object PaymentDetails { get; set; } = default!;
			public bool AllowContainerToBasket { get; set; }
            public object ContainerStateANPDTO { get; set; } = default!;
			public Containerstatedto ContainerStateDTO { get; set; } = default!;
			public object ContainerStateMissingDefaultDTO { get; set; } = default!;
			public object InviteeId { get; set; } = default!;
			public object InviteeName { get; set; } = default!;
			public bool IsStoreMenuTimeSelected { get; set; }
            public int ProductType { get; set; }
            public int ProductTypeId { get; set; }
            public object ProductUpSellOfferGroupId { get; set; } = default!;
			public object ProductUpSellOfferId { get; set; } = default!;
			public int Quantity { get; set; }
            public object Reference { get; set; } = default!;
		}

        public class Product
        {
            public object Context { get; set; } = default!;
			public bool IsDiscountProcessingRequired { get; set; }
            public object PaymentDetails { get; set; } = default!;
			public bool AllowContainerToBasket { get; set; }
            public object ContainerStateANPDTO { get; set; } = default!;
			public Containerstatedto ContainerStateDTO { get; set; } = default!;
			public object ContainerStateMissingDefaultDTO { get; set; } = default!;
			public object InviteeId { get; set; } = default!;
			public object InviteeName { get; set; } = default!;
			public bool IsStoreMenuTimeSelected { get; set; }
            public int ProductType { get; set; }
            public int ProductTypeId { get; set; }
            public object ProductUpSellOfferGroupId { get; set; } = default!;
			public object ProductUpSellOfferId { get; set; } = default!;
			public int Quantity { get; set; }
            public object Reference { get; set; } = default!;
		}

        public class Containerstatedto
        {
            public int ParentId { get; set; }
            public int ParentProductId { get; set; }
            public int ProductId { get; set; }
            public object ProductKey { get; set; } = default!;
			public object[] ProductModifiers { get; set; } = default!;
			public int Quantity { get; set; }
            public object Reference { get; set; } = default!;
		}
    }
}
