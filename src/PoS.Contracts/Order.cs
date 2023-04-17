using System;
using System.Collections.Generic;
using System.Linq;

namespace PoS.Contracts
{
	public record Order
    {
		public string AggregatorOrderId { get; set; } = default!;
		public IReadOnlyList<Item> Items { get; set; } = default!;
		public string StoreId { get; set; } = default!;

		public record Item
        {
            public int ProductId { get; set; }

            public int Quantity { get; set; }

			private List<Item> _modifiers = new();
			public IReadOnlyList<Item> Modifiers
			{
				get
				{
					return _modifiers;
				}
				set
				{
					if(value == null)
						throw new ArgumentOutOfRangeException(nameof(value));

					_modifiers = value.GroupBy(x => x.ProductId,
					(_, items) => items.First() with { Quantity = items.Sum(x => x.Quantity) }).ToList();
				}
			}

			public int ParentProductId { get; set; }
		}
    }
}
