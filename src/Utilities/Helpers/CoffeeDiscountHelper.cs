namespace Utilities.Helpers
{
	public static class CoffeeDiscountHelper
	{
		// 20% discount (keep as multiplier of 0.80)
		private const decimal BreakfastDiscountFactor = 0.80m;
		private static readonly string[] DiscountedCoffees = { "filter coffee with milk", "filter coffee", "cappuccino" };

		public static decimal ApplyBreakfastDiscount(string? itemName, decimal price)
		{
			if (!ShouldApplyDiscount(itemName))
				return price;
			return decimal.Round(price * BreakfastDiscountFactor, 2, MidpointRounding.AwayFromZero);
		}

		public static bool ShouldApplyDiscount(string? itemName)
		{
			if (string.IsNullOrWhiteSpace(itemName))
				return false;

			var lower = itemName.ToLowerInvariant();
			return DiscountedCoffees.Any(coffee => lower.Contains(coffee));
		}
	}
}
