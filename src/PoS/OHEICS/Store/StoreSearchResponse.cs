using System;
using Newtonsoft.Json;

namespace PoS.OHEICS.Store
{
	internal class StoreSearchResponse : ResponseBase<Storelist[]>
	{
		private ResponseBody storeBody = default!;

		[JsonProperty("D")]
		public ResponseBody StoreResponse
		{
			get { return storeBody; }
			set
			{
				storeBody = value;
				this.Body = new ResponseBase<Storelist[]>.ResponseBody
				{
					Data = value.StoreList,
					ErrorMessage = value.ErrorMessage,
					IsSuccess = value.IsSuccess
				};
			}
		}
		public new class ResponseBody
		{
			public bool IsSuccess { get; set; } = default!;
			public string ErrorMessage { get; set; } = default!;
			public Storelist[] StoreList { get; set; } = default!;
		}
	}

	public class Storelist
	{
		public string __type { get; set; }
		//public int? CateringDelayHoursOnOrderOption { get; set; }
		//public int? CateringOrderCancelHourLimit { get; set; }
		//public int? CateringOrderConfirmationHourLimit { get; set; }
		//public Currency Currency { get; set; }
		//public DateTime DatePosLastTest { get; set; }
		//public int DistanceInKmsFromSearchOrigin { get; set; }
		//public int DistanceInMilesFromSearchOrigin { get; set; }
		//public string Email { get; set; }
		//public bool IsCollectionStore { get; set; }
		//public bool IsFavoriteStore { get; set; }
		//public bool IsLastPosTestSucessful { get; set; }
		//public bool IsPrimary { get; set; }
		//public int MaxFutureOrderDays { get; set; }
		//public Openinghour[] OpeningHours { get; set; }
		//public int Priority { get; set; }
		//public int SpecialInstructionsMaxLength { get; set; }
		//public Storeaddress StoreAddress { get; set; }
		//public object[] StoreAttributeList { get; set; }
		  public int StoreId { get; set; }
		//public object[] StoreKeyValuePairList { get; set; }
		//public string StoreMessage { get; set; }
		  public string StoreName { get; set; }
		//public bool SupportsDeliveryToSearchAddress { get; set; }
		//public string TelephoneNumber { get; set; }
		//public object TimeZoneInfo { get; set; }
	}

	public class Currency
	{
		public string __type { get; set; }
		public string BaseCulture { get; set; }
		public string CurrencyFormat { get; set; }
		public string CurrencyIsoCode { get; set; }
		public string CurrencyName { get; set; }
		public string CurrencySymbol { get; set; }
		public bool IsCurrencySymbolAfter { get; set; }
	}

	public class Storeaddress
	{
		public string __type { get; set; }
		public object AddressDescription { get; set; }
		public int AddressId { get; set; }
		public object AddressSearchId { get; set; }
		public int AddressType { get; set; }
		public string BuildingLetter { get; set; }
		public string BuildingName { get; set; }
		public string BuildingNumber { get; set; }
		public object BuildingNumberHigh { get; set; }
		public object BuildingNumberLow { get; set; }
		public int BuildingNumberParity { get; set; }
		public int CountryId { get; set; }
		public object CountryText { get; set; }
		public object CustomerAddressDescription { get; set; }
		public string District { get; set; }
		public object FloorNumber { get; set; }
		public object IPAddress { get; set; }
		public object Intersection { get; set; }
		public bool IsFavourite { get; set; }
		public object Landmark { get; set; }
		public int Latitude { get; set; }
		public int Longitude { get; set; }
		public object OrganisationName { get; set; }
		public string PostCodeOrZip { get; set; }
		public object ProviderAddressKey { get; set; }
		public object RoomNumber { get; set; }
		public object RoomNumberHigh { get; set; }
		public object RoomNumberLow { get; set; }
		public int RoomNumberParity { get; set; }
		public string StreetName { get; set; }
		public object TaxNumber { get; set; }
		public string Territory { get; set; }
		public string TownCity { get; set; }
		public object TradezoneId { get; set; }
	}

	public class Openinghour
	{
		public string __type { get; set; }
		public object[] CollectionTimePeriods { get; set; }
		public string DayOfWeek { get; set; }
		public object[] DeliveryTimePeriods { get; set; }
		public string LocalizedDayOfWeek { get; set; }
		public Openingperiod[] OpeningPeriods { get; set; }
		public string StoreCloseMessge { get; set; }
		public bool StoreOpen { get; set; }
	}

	public class Openingperiod
	{
		public string __type { get; set; }
		public string CloseTime { get; set; }
		public string OpenTime { get; set; }
	}
}

