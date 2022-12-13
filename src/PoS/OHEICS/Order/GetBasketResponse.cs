using System;
using Newtonsoft.Json;

namespace PoS.OHEICS.Order
{
	internal class GetBasketResponse : ResponseBase<Basket>
	{
		private ResponseBody basketBody = default!;

		[JsonProperty("D")]
		public ResponseBody BasketBody
		{
			get { return basketBody; }
			set
			{
				basketBody = value;
				this.Body = new ResponseBase<Basket>.ResponseBody
				{
					Data = value.Basket,
					ErrorMessage = value.ErrorMessage,
					IsSuccess = value.IsSuccess
				};
			}
		}

		public new class ResponseBody
		{
			public bool IsSuccess { get; set; } = default!;
			public string ErrorMessage { get; set; } = default!;
			public Basket Basket { get; set; } = default!;
		}
	}

	public class Basket
	{
		public string __type { get; set; } = default!;
		public object AppliedDiscounts { get; set; } = default!;
		public object AvailableDiscounts { get; set; } = default!;
		public int BasketId { get; set; }
		public object[] BasketItemMessages { get; set; } = default!;
		public Basketitem[] BasketItems { get; set; } = default!;
		public object[] BasketSurcharges { get; set; } = default!;
		public object[] BasketTaxes { get; set; } = default!;
		public float BasketTotal { get; set; }
		public int DeliveryChargeAmount { get; set; }
		public float DiscountAmount { get; set; }
		public bool IsCheckoutAllowed { get; set; }
		public bool IsDiscountAllowed { get; set; }
		public int MaximumOrderValue { get; set; }
		public int MinimumOrderValue { get; set; }
		public int NetItemTotal { get; set; }
		public DateTime OrderTime { get; set; }
		public int SavedAmount { get; set; }
		public int TaxChargeAmount { get; set; }
		public object VoucherCode { get; set; } = default!;
		public object VoucherDescription { get; set; } = default!;
		public int VoucherDiscountAmount { get; set; }
		public bool VoucherDiscountIsPercentage { get; set; }
		public object VoucherId { get; set; } = default!;
		public object[] VoucherResult { get; set; } = default!;
	}

	public class Basketitem
	{
		public string __type { get; set; } = default!;
		public Basketitem[] BasketItemCollection { get; set; } = default!;
		public int BasketItemId { get; set; }
		public string ConfigurationAlias { get; set; } = default!;
		public string Description { get; set; } = default!;
		public int DisplayOrder { get; set; }
		public object InviteeId { get; set; } = default!;
		public string InviteeName { get; set; } = default!;
		public bool IsConfigurationRequired { get; set; }
		public bool IsDefault { get; set; }
		public bool IsOfferProduct { get; set; }
		public bool IsSurcharge { get; set; }
		public bool IsUpdateable { get; set; }
		public bool IsVisible { get; set; }
		public float LineTotal { get; set; }
		public string MarketingDescription { get; set; } = default!;
		public int MinimumOrderValue { get; set; }
		public int OfferAdded { get; set; }
		public object ParentProductId { get; set; } = default!;
		public float Price { get; set; }
		public float PriceWithTaxAndDiscount { get; set; }
		public int ProductId { get; set; }
		public int Quantity { get; set; }
		public string Reference { get; set; } = default!;
		public object SurchargeName { get; set; } = default!;
		public int SurchargeType { get; set; }
		public int UnitAmountOfDiscount { get; set; }
		public int UnitAmountOfTax { get; set; }
		public float UnitPrice { get; set; }
	}
}
