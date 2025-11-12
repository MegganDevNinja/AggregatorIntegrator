using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Automation.Models
{
	public class PriceUpdateDTO
	{
		public string Sku { get; set; } = default!;
		public string MealName { get; set; } = default!;
		public string Group { get; set; } = default!;
		public string NewPrice { get; set; } = default!;

		public decimal FormattedPrice
		{
			get
			{
				if (decimal.TryParse(NewPrice, out var priceValue))
				{
					return Math.Round(priceValue, 2, MidpointRounding.AwayFromZero);
				}
				else
				{
					throw new FormatException($"Invalid price format: {NewPrice}");
				}
			}
		}
	}
}
