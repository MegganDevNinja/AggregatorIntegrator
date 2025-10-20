
using System.Collections.Generic;
using System.Linq;

namespace UberEats.Menu
{
	public static class Extensions
	{
		const string Culture = "en-US";
		const string ItemType = "ITEM";

		public static Title CreateTitle(this Title title, string value)
		{
			title.translations.Add(Culture, value);
			return title;
		}

		public static Description CreateDescription(this Description description, string value)
		{
			description.translations.Add(Culture, value);
			return description;
		}

		public static Entity AsEntity(this Item item)
		{
			return new Entity()
			{
				id = item.id,
				type = ItemType,
				is_limited = item.is_limited,
				is_breakfast = item.is_breakfast
			};
		}

		public static Modifier_Options AsModifierOption(this Item item)
		{
			return new Modifier_Options()
			{
				id = item.id,
				type = ItemType
			};
		}

		public static IEnumerable<Modifier_Options> AsModifierOptions(this IEnumerable<Item> items)
		{
			var options = new List<Modifier_Options>();

			foreach (var item in items) 
			{
				options.Add(item.AsModifierOption());
			}
			return options;
		}
	}
}
