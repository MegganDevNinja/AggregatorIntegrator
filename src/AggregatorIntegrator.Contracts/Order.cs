using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using static System.String;

namespace AggregatorIntegrator.Contracts
{
	public record Order
	{
		public static Order CreateOrder(string id, string orderType, string storeId, decimal orderTotal, IList<Item> items, OrderStatus status, OrderAggregator aggregator, string title = default!, bool isComboMeal = false) =>
			new(id, orderType, storeId, title, orderTotal, items, status, aggregator);

		public static Order InitializeOrder(string id, string orderType, OrderStatus status, OrderAggregator aggregator) =>
			new(id, orderType, status, aggregator);

		public static Order CreateUberOrder(string id, string displayId, string orderType, string storeId, decimal orderTotal, IList<Item> items, OrderStatus status, OrderAggregator aggregator, string title = default!,
			string specialInstructions = default!) =>
			new(id, displayId, orderType, storeId, title, orderTotal, items, status, aggregator, specialInstructions);


		public static Order CreateKioskOrder(string id, int orderType, string storeId, IList<Item> items, OrderStatus status, OrderAggregator aggregator, string reference,
			IList<Tender> tenders, string? tableNumber, bool isKioskOrder) =>
			new(id, orderType, storeId, items, status, aggregator, reference, tenders, tableNumber, isKioskOrder);

		public static Order UpdateKioskOrder(string id, int orderType, string storeId, IList<Item> items, OrderStatus status, OrderAggregator aggregator, string reference,
			IList<Tender> tenders, string? tableNumber, bool isKioskOrder) =>
			new(id, orderType, storeId, items, status, aggregator, reference, tenders, tableNumber, isKioskOrder);

		private Order() { }

		private Order(string id, string orderType, OrderStatus status, OrderAggregator aggregator)
		{
			if (IsNullOrWhiteSpace(id))
			{
				throw new ArgumentNullException(nameof(id));
			}

			if (IsNullOrWhiteSpace(orderType))
			{
				throw new ArgumentNullException(nameof(orderType));
			}

			Id = id;
			OrderType = orderType;
			Items = new List<Item>();
			Status = status.ToString();
			Aggregator = aggregator;
		}

		private Order(string id, string orderType, string storeId, string title, decimal orderTotal, IList<Item> items, OrderStatus status, OrderAggregator aggregator)
		{
			if (IsNullOrWhiteSpace(id))
			{
				throw new ArgumentNullException(nameof(id));
			}

			if (IsNullOrWhiteSpace(orderType))
			{
				throw new ArgumentNullException(nameof(orderType));
			}

			if (IsNullOrWhiteSpace(storeId))
			{
				throw new ArgumentException("Invalid store id", nameof(storeId));
			}

			if (!items.Any())
			{
				throw new ArgumentException("Has to contain items", nameof(items));
			}

			Id = id;
			OrderType = orderType;
			StoreId = storeId;
			Title = title;
			OrderTotal = orderTotal;
			Items = items.ToList();
			Status = status.ToString();
			Aggregator = aggregator;
			//Tenders = new List<Tender>(); 
		}

		public Order(string id, string displayId, string orderType, string storeId, string title, decimal orderTotal, IList<Item> items, OrderStatus status, OrderAggregator aggregator,
			string specialInstructions = default!)
		{
			Id = id;
			DisplayId = displayId;
			OrderType = orderType;
			StoreId = storeId;
			Title = title;
			OrderTotal = orderTotal;
			Items = items.ToList(); ;
			Status = status.ToString();
			Aggregator = aggregator;
			SpecialInstructions = specialInstructions ?? string.Empty;
		}


		public Order(string id, int orderType, string storeId, IList<Item> items, OrderStatus status, OrderAggregator aggregator, string reference, IList<Tender> tenders, string? tableNumber, bool isKioskOrder)
		{
			Id = id;
			Reference = reference;
			TSOrderType = orderType;
			StoreId = storeId;
			TableNumber = tableNumber?.ToString();
			Items = items.ToList(); ;
			Status = status.ToString();
			Aggregator = aggregator;
			Tenders = tenders.ToList();
			IsKioskOrder = isKioskOrder;
		}

		public string Id { get; init; } = default!;

		public string OrderType { get; init; } = default!; // Delivery or Collection

		public int TSOrderType { get; init; } // 1 = Eat In / 2= Takeaway

		public string Title { get; init; } = default!;

		public string SpecialInstructions { get; set; } = default!;

		public string StoreId { get; init; } = default!;

		public string? TableNumber { get; set; }

		public IReadOnlyList<Item> Items { get; init; } = default!;

		public decimal ComboTotal => Items.Sum(x => x.Price * x.Quantity);
		public decimal OrderTotal { get; set; }

		public OrderAggregator Aggregator { get; set; }

		public Uri AggregatorEndpoint { get; set; } = default!;

		public string Status { get; set; }
		public string DisplayId { get; }
		public string Reference { get; set; }

		public IReadOnlyList<Tender> Tenders { get; set; } = default!;

		public string OrderDisplayId(string displayId) => !string.IsNullOrEmpty(displayId) ? displayId : Id;

		public string ReceiptText(int orderType, string displayId) => 
			orderType == 2 
			|| orderType == 4 
			|| string.IsNullOrEmpty(TableNumber) 
			? OrderDisplayId(displayId)
			: $"{OrderDisplayId(displayId)}(Tbl:{TableNumber})";

		public bool IsKioskOrder { get; set; } = false;


		public static Item MainItem(string sku, decimal orderingPrice) => new(sku, orderingPrice, 1, new List<Item>(), string.Empty, true, false, false);

		public record Item
		{
			public Item(string sku, decimal price, int quantity, IEnumerable<Item> modifiers, string name = default!, bool isMainItem = false, bool isCondiment = false, bool isComboMeal = false,
				string specialInstructions = default!)
			{
				Name = name;
				IsMainItem = isMainItem;
				IsCondiment = isCondiment;
				Sku = sku;
				Price = price;
				Quantity = quantity;
				Modifiers = modifiers ?? new List<Item>();
				IsCondiment = isCondiment;
				IsComboMeal = isComboMeal;
				SpecialInstructions = specialInstructions ?? string.Empty;
			}

			public string Sku { get; }

			public decimal Price { get; }

			public int Quantity { get; }
			public bool IsComboMeal { get; init; }
			public string Name { get; }
			public string SpecialInstructions { get; set; }
			public bool IsMainItem { get; set; }
			public bool IsCondiment { get; set; }
			public IEnumerable<Item> Modifiers { get; }
		}

		public record Tender
		{
			public int TenderId { get; set; }

			public decimal Total { get; set; }
		}
	}
}
