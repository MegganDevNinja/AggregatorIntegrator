
namespace UberEats.Menu
{
	public static class Extensions
	{
		const string culture = "en-US";

		public static Title CreateTitle(this Title title, string value)
		{
			title.translations.Add(culture, value);
			return title;
		}

		public static Description CreateDescription(this Description description, string value)
		{
			description.translations.Add(culture, value);
			return description;
		}

		public static Entity AsEntity(this Item item)
		{
			return new Entity()
			{
				id = item.id,
				type = "ITEM"
			};
		}
	}
}
