using System.Collections.Generic;
using System.Linq;

namespace UberEats.Menu
{
	public static class Extensions
	{
		private const string Culture = "en-US";
		private const string ItemType = "ITEM";
		private const string FallbackTitle = "Menu Item";

		public static Title CreateTitle(this Title title, string value)
		{
			if (title.translations is null)
				title.translations = new Dictionary<string, string>();

			var sanitized = string.IsNullOrWhiteSpace(value) ? FallbackTitle : value.Trim();
			title.translations[Culture] = sanitized;

			return title;
		}

		public static Description CreateDescription(this Description description, string value)
		{
			if (description.translations is null)
				description.translations = new Dictionary<string, string>();

			var sanitized = string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
			description.translations[Culture] = sanitized;
			return description;
		}

		public static Entity AsEntity(this Item item) =>
			new Entity
			{
				id = item.id,
				type = ItemType,
				is_limited = item.is_limited,
				is_breakfast = item.is_breakfast
			};

		public static Modifier_Options AsModifierOption(this Item item) =>
			new Modifier_Options
			{
				id = item.id,
				type = ItemType
			};

		public static IEnumerable<Modifier_Options> AsModifierOptions(this IEnumerable<Item> items)
		{
			var list = new List<Modifier_Options>();
			foreach (var item in items)
				list.Add(item.AsModifierOption());
			return list;
		}
	}
}
