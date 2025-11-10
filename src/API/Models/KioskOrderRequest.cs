using System;
using System.Text.Json.Serialization;
using AggregatorIntegrator.Contracts;
using Common;
using Newtonsoft.Json;

namespace API.Models
{
	public class KioskOrderRequest : BaseOrderRequest
	{
		public override string Aggregator => nameof(OrderAggregator.Kiosk);

		[JsonPropertyName("id")]
		public string Id
		{
			get
			{
				return OrderId;
			}
			set
			{
				OrderId = value;
			}
		}

		[JsonPropertyName("reference")]
		public string Reference { get; set; } = default!;

		[JsonPropertyName("orderType")]
		public int OrderType { get; set; } = default!;

		[JsonPropertyName("tenders")]
		public Tender[] Tenders { get; set; } = default!; 

		[JsonPropertyName("type")]
		public string Type { get; set; } = default!;

		[JsonPropertyName("notes")]
		public string Notes { get; set; } = default!;

		[JsonPropertyName("store_id")]
		public string StoreId { get; set; } = default!;

		[JsonPropertyName("items")]
		public KioskItem[] Items { get; set; } = default!;

		[JsonPropertyName("tableNumber")]
		public string? TableNumber { get; set; } = default!;

		[JsonPropertyName("total")]
		public decimal Total { get; set; }

		[JsonPropertyName("OrderPaymentOption")]
		public OrderPaymentOption OrderPaymentOption { get; set; } = OrderPaymentOption.Card;

		[JsonPropertyName("session_id")]
		public string SessionId { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
	}
}
