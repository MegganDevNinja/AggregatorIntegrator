using System;
using System.Collections.Generic;
using System.Linq;
using static System.String;

namespace AggregatorIntegrator.Contracts
{
	public record Order
	{
		public static Order CreateOrder(string id, string orderType, string storeId, IList<Item> items, OrderStatus status) =>
			new(id, orderType, storeId, items, status);

		public static Order InitializeOrder(string id, string orderType, OrderStatus status) =>
			new(id, orderType, status);

		private Order() { }

		private Order(string id, string orderType, OrderStatus status)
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
			Status = status;
		}

		private Order(string id, string orderType, string storeId, IList<Item> items, OrderStatus status)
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
			Items = items.ToList();
			Status = status;
		}

		public string Id { get; init; } = default!;

		public string OrderType { get; init; } = default!; // Delivery or Collection

		public string Notes { get; set; } = default!;

		public string StoreId { get; init; } = default!;

		public IReadOnlyList<Item> Items { get; init; } = default!;

		public decimal Total => Items.Sum(x => x.Price * x.Quantity);

		public Uri AggregatorEndpoint { get; set; } = default!;

		public OrderStatus Status { get; set; }

		public record Item
		{
			public Item(string sku, decimal price, int quantity, IEnumerable<Item> modifiers)
			{
				if (IsNullOrWhiteSpace(sku))
				{
					throw new ArgumentException("Invalid or empty sku", nameof(sku));
				}

				if (price <= 0)
				{
					throw new ArgumentException("Invalid price", nameof(price));
				}

				if (quantity <= 0)
				{
					throw new ArgumentException("Invalid quantity", nameof(quantity));
				}

				Sku = sku;
				Price = price;
				Quantity = quantity;
				Modifiers = modifiers ?? new List<Item>();
			}

			public string Sku { get; }

			public decimal Price { get; }

			public int Quantity { get; }

			public IEnumerable<Item> Modifiers { get; }
		}
	}
}
