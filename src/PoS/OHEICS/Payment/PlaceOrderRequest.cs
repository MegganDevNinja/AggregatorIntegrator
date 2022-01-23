namespace PoS.OHEICS.Payment
{
    internal class PlaceOrderRequest
    {
        public Session session { get; set; }
        public Request request { get; set; }

        public class Request
        {
            public Billingaddress BillingAddress { get; set; }
            public bool CalculateTaxFromPOS { get; set; }
            public object CallbackComments { get; set; }
            public object CheckId { get; set; }
            public bool ConfirmOrder { get; set; }
            public string ContactEmailPrimary { get; set; }
            public string ContactTelephonePrimary { get; set; }
            public object Context { get; set; }
            public Deliveryaddress DeliveryAddress { get; set; }
            public int FacebookUserId { get; set; }
            public string FirstName { get; set; }
            public bool IsCallbackRequired { get; set; }
            public string LastName { get; set; }
            public bool MarketingOptIn { get; set; }
            public object NumberOfGuests { get; set; }
            public string OrderGeneralNotes { get; set; }
            public string OrderNickName { get; set; }
            public object OrderOptions { get; set; }
            public bool OrderStatusTrackerEnabled { get; set; }
            public object OrderStatusTrackerUrl { get; set; }
            public object PlaceOrderAttributes { get; set; }
            public object ReasonCode { get; set; }
            public object ReasonCodeId { get; set; }
            public bool SavePaymentCard { get; set; }
            public object ShopperIPAddress { get; set; }
            public object SiteRootUrl { get; set; }
            public object StoreAddressLocalisationConfiguration { get; set; }
            public int Title { get; set; }
            public bool UseDeliveryStoreAddressConfiguration { get; set; }
            public PaymentDto[] OrderPayments { get; set; }
        }

        public class Billingaddress
        {
            public object AddressDescription { get; set; }
            public int AddressId { get; set; }
            public object AddressSearchId { get; set; }
            public int AddressType { get; set; }
            public object BuildingLetter { get; set; }
            public object BuildingName { get; set; }
            public object BuildingNumber { get; set; }
            public object BuildingNumberHigh { get; set; }
            public object BuildingNumberLow { get; set; }
            public int BuildingNumberParity { get; set; }
            public int CountryId { get; set; }
            public object CountryText { get; set; }
            public object CustomerAddressDescription { get; set; }
            public object District { get; set; }
            public object FloorNumber { get; set; }
            public object IPAddress { get; set; }
            public object Intersection { get; set; }
            public bool IsFavourite { get; set; }
            public object Landmark { get; set; }
            public int Latitude { get; set; }
            public int Longitude { get; set; }
            public object OrganisationName { get; set; }
            public object PostCodeOrZip { get; set; }
            public object ProviderAddressKey { get; set; }
            public object RoomNumber { get; set; }
            public object RoomNumberHigh { get; set; }
            public object RoomNumberLow { get; set; }
            public int RoomNumberParity { get; set; }
            public string StreetName { get; set; }
            public object TaxNumber { get; set; }
            public object Territory { get; set; }
            public string TownCity { get; set; }
            public object TradezoneId { get; set; }
        }

        public class Deliveryaddress
        {
            public object AddressDescription { get; set; }
            public int AddressId { get; set; }
            public object AddressSearchId { get; set; }
            public int AddressType { get; set; }
            public object BuildingLetter { get; set; }
            public object BuildingName { get; set; }
            public object BuildingNumber { get; set; }
            public object BuildingNumberHigh { get; set; }
            public object BuildingNumberLow { get; set; }
            public int BuildingNumberParity { get; set; }
            public int CountryId { get; set; }
            public object CountryText { get; set; }
            public object CustomerAddressDescription { get; set; }
            public object District { get; set; }
            public object FloorNumber { get; set; }
            public object IPAddress { get; set; }
            public object Intersection { get; set; }
            public bool IsFavourite { get; set; }
            public object Landmark { get; set; }
            public int Latitude { get; set; }
            public int Longitude { get; set; }
            public object OrganisationName { get; set; }
            public object PostCodeOrZip { get; set; }
            public object ProviderAddressKey { get; set; }
            public object RoomNumber { get; set; }
            public object RoomNumberHigh { get; set; }
            public object RoomNumberLow { get; set; }
            public int RoomNumberParity { get; set; }
            public string StreetName { get; set; }
            public object TaxNumber { get; set; }
            public object Territory { get; set; }
            public string TownCity { get; set; }
            public object TradezoneId { get; set; }
        }

        internal class PaymentDto
        {
            public decimal Amount { get; set; }
            public int PaymentMethodType { get; set; }
        }
    }
}
