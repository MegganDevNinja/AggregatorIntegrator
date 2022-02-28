namespace PoS.OHEICS.Order
{
    internal class GetBasketAddProductsRequest
    {
        public Session session { get; set; }
        public Product[] request { get; set; }

        public class RequestBody
        {
            public object Context { get; set; }
            public bool IsDiscountProcessingRequired { get; set; }
            public object PaymentDetails { get; set; }
            public bool AllowContainerToBasket { get; set; }
            public object ContainerStateANPDTO { get; set; }
            public Containerstatedto ContainerStateDTO { get; set; }
            public object ContainerStateMissingDefaultDTO { get; set; }
            public object InviteeId { get; set; }
            public object InviteeName { get; set; }
            public bool IsStoreMenuTimeSelected { get; set; }
            public int ProductType { get; set; }
            public int ProductTypeId { get; set; }
            public object ProductUpSellOfferGroupId { get; set; }
            public object ProductUpSellOfferId { get; set; }
            public int Quantity { get; set; }
            public object Reference { get; set; }
        }

        public class Product
        {
            public object Context { get; set; }
            public bool IsDiscountProcessingRequired { get; set; }
            public object PaymentDetails { get; set; }
            public bool AllowContainerToBasket { get; set; }
            public object ContainerStateANPDTO { get; set; }
            public Containerstatedto ContainerStateDTO { get; set; }
            public object ContainerStateMissingDefaultDTO { get; set; }
            public object InviteeId { get; set; }
            public object InviteeName { get; set; }
            public bool IsStoreMenuTimeSelected { get; set; }
            public int ProductType { get; set; }
            public int ProductTypeId { get; set; }
            public object ProductUpSellOfferGroupId { get; set; }
            public object ProductUpSellOfferId { get; set; }
            public int Quantity { get; set; }
            public object Reference { get; set; }
        }

        public class Containerstatedto
        {
            public int ParentId { get; set; }
            public int ParentProductId { get; set; }
            public int ProductId { get; set; }
            public object ProductKey { get; set; }
            public object[] ProductModifiers { get; set; }
            public int Quantity { get; set; }
            public object Reference { get; set; }
        }
    }
}
