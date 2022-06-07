using System;

namespace PoS.OHEICS.Store
{
	internal class StoreSearchRequest
	{
		public Session session { get; set; }
		public Request request { get; set; }

		public class Request
		{
			public object Context { get; set; }
			public object AccountCode { get; set; }
			public Address Address { get; set; }
			public int ClientOrderType { get; set; }
			public bool IncludeOrderTypeOpeningTimes { get; set; }
			public DateTime OrderTime { get; set; }
			public bool SortByBusinessDay { get; set; }
			public int StoreAttributeId { get; set; }
			public bool UseStoreSearchProvider { get; set; }
		}

		public class Address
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
			public object StreetName { get; set; }
			public object TaxNumber { get; set; }
			public object Territory { get; set; }
			public object TownCity { get; set; }
			public object TradezoneId { get; set; }
		}
	}
}
