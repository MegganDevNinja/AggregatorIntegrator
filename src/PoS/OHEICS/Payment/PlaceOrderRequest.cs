namespace PoS.OHEICS.Payment
{
    internal class PlaceOrderRequest
    {
        public Session session { get; set; } = default!;
		public Request request { get; set; } = default!;

		public class Request
        {
            public Billingaddress BillingAddress { get; set; } = default!;
			public bool CalculateTaxFromPOS { get; set; }
			public int ChannelPaymentMethodId { get; set; }
            public object CallbackComments { get; set; } = default!;
			public object CheckId { get; set; } = default!;
			public bool ConfirmOrder { get; set; }
            public string ContactEmailPrimary { get; set; } = default!;
			public string ContactTelephonePrimary { get; set; } = default!;
			public object Context { get; set; } = default!;
			public Deliveryaddress DeliveryAddress { get; set; } = default!;
			public int FacebookUserId { get; set; }
            public string FirstName { get; set; } = default!;
			public bool IsCallbackRequired { get; set; }
            public string LastName { get; set; } = default!;
			public bool MarketingOptIn { get; set; }
            public object NumberOfGuests { get; set; } = default!;
			public string OrderGeneralNotes { get; set; } = default!;
			public string OrderName { get; set; } = default!;
			public object OrderOptions { get; set; } = default!;
			public bool OrderStatusTrackerEnabled { get; set; }
            public object OrderStatusTrackerUrl { get; set; } = default!;
			public PlaceOrderAttribute[] PlaceOrderAttributes { get; set; } = default!;
			public object ReasonCode { get; set; } = default!;
			public object ReasonCodeId { get; set; } = default!;
            public object ShopperIPAddress { get; set; } = default!;
			public object SiteRootUrl { get; set; } = default!;
			public object StoreAddressLocalisationConfiguration { get; set; } = default!;
			public int Title { get; set; }
            public bool UseDeliveryStoreAddressConfiguration { get; set; }
            public PaymentDto[] OrderPayments { get; set; } = default!;
		}

        public class Billingaddress
        {
            public object AddressDescription { get; set; } = default!;
			public int AddressId { get; set; }
            public object AddressSearchId { get; set; } = default!;
			public int AddressType { get; set; }
            public object BuildingLetter { get; set; } = default!;
			public object BuildingName { get; set; } = default!;
			public object BuildingNumber { get; set; } = default!;
			public object BuildingNumberHigh { get; set; } = default!;
			public object BuildingNumberLow { get; set; } = default!;
			public int BuildingNumberParity { get; set; }
            public int CountryId { get; set; }
            public object CountryText { get; set; } = default!;
			public object CustomerAddressDescription { get; set; } = default!;
			public object District { get; set; } = default!;
			public object FloorNumber { get; set; } = default!;
			public object IPAddress { get; set; } = default!;
			public object Intersection { get; set; } = default!;
			public bool IsFavourite { get; set; }
            public object Landmark { get; set; } = default!;
			public int Latitude { get; set; }
            public int Longitude { get; set; }
            public object OrganisationName { get; set; } = default!;
			public object PostCodeOrZip { get; set; } = default!;
			public object ProviderAddressKey { get; set; } = default!;
			public object RoomNumber { get; set; } = default!;
			public object RoomNumberHigh { get; set; } = default!;
			public object RoomNumberLow { get; set; } = default!;
			public int RoomNumberParity { get; set; }
            public string StreetName { get; set; } = default!;
			public object TaxNumber { get; set; } = default!;
			public object Territory { get; set; } = default!;
			public string TownCity { get; set; } = default!;
			public object TradezoneId { get; set; } = default!;
		}

        public class Deliveryaddress
        {
            public object AddressDescription { get; set; } = default!;
			public int AddressId { get; set; }
            public object AddressSearchId { get; set; } = default!;
			public int AddressType { get; set; }
            public object BuildingLetter { get; set; } = default!;
			public object BuildingName { get; set; } = default!;
			public object BuildingNumber { get; set; } = default!;
			public object BuildingNumberHigh { get; set; } = default!;
			public object BuildingNumberLow { get; set; } = default!;
			public int BuildingNumberParity { get; set; }
            public int CountryId { get; set; }
            public object CountryText { get; set; } = default!;
			public object CustomerAddressDescription { get; set; } = default!;
			public object District { get; set; } = default!;
			public object FloorNumber { get; set; } = default!;
			public object IPAddress { get; set; } = default!;
			public object Intersection { get; set; } = default!;
			public bool IsFavourite { get; set; }
            public object Landmark { get; set; } = default!;
			public int Latitude { get; set; }
            public int Longitude { get; set; }
            public object OrganisationName { get; set; } = default!;
			public string PostCodeOrZip { get; set; } = default!;
			public object ProviderAddressKey { get; set; } = default!;
			public object RoomNumber { get; set; } = default!;
			public object RoomNumberHigh { get; set; } = default!;
			public object RoomNumberLow { get; set; } = default!;
			public int RoomNumberParity { get; set; }
            public string StreetName { get; set; } = default!;
			public object TaxNumber { get; set; } = default!;
			public object Territory { get; set; } = default!;
			public string TownCity { get; set; } = default!;
			public object TradezoneId { get; set; } = default!;
		}

		internal class PlaceOrderAttribute 
		{ 
			public string Key { get; set; }
			public bool Value { get; set; }
			public int KeyValueId { get; set; }
		}

        internal class PaymentDto
        {
            public decimal Amount { get; set; }
            public int PaymentMethodType { get; set; }
        }
    }
}
