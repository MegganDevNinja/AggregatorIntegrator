#nullable disable

namespace UberEats.Menu
{
	internal class UberEatsMenu
	{
		public Item[] items { get; set; }
		public Display_Options display_options { get; set; }
		public Menu[] menus { get; set; }
		public Category[] categories { get; set; }
		public Modifier_Groups[] modifier_groups { get; set; }
	}

	public class Display_Options
	{
		public bool disable_item_instructions { get; set; }
	}

	public class Item
	{
		public string id { get; set; }
		public Description description { get; set; }
		public Title title { get; set; }
		public Quantity_Info quantity_info { get; set; }
		public string external_data { get; set; }
		public Modifier_Group_Ids modifier_group_ids { get; set; }
		public Price_Info price_info { get; set; }
		public Tax_Info tax_info { get; set; }
	}

	public class Description
	{
		public Translations translations { get; set; }
	}

	public class Translations
	{
		public string en_us { get; set; }
	}

	public class Title
	{
		public Translations translations { get; set; }
	}

	public class Quantity_Info
	{
		public QuantityConstraintOverride[] overrides { get; set; }
	}

	public class QuantityConstraintOverride
	{
		public string context_type { get; set; }
		public string context_value { get; set; }
		public Quantity quantity { get; set; }
	}

	public class Quantity
	{
		public int max_permitted { get; set; }
	}

	public class Modifier_Group_Ids
	{
		public string[] ids { get; set; }
	}

	public class Price_Info
	{
		public int price { get; set; }
		public PriceOverride[] overrides { get; set; }
	}

	public class PriceOverride
	{
		public string context_type { get; set; }
		public string context_value { get; set; }
		public int price { get; set; }
	}

	public class Tax_Info
	{
		public int tax_rate { get; set; }
	}

	public class Menu
	{
		public Service_Availability[] service_availability { get; set; }
		public string[] category_ids { get; set; }
		public string id { get; set; }
		public Title title { get; set; }
	}

	public class Service_Availability
	{
		public Time_Periods[] time_periods { get; set; }
		public string day_of_week { get; set; }
	}

	public class Time_Periods
	{
		public string start_time { get; set; }
		public string end_time { get; set; }
	}

	public class Category
	{
		public Entity[] entities { get; set; }
		public string id { get; set; }
		public Title title { get; set; }
	}

	public class Entity
	{
		public string type { get; set; }
		public string id { get; set; }
	}

	public class Modifier_Groups
	{
		public Quantity_Info1 quantity_info { get; set; }
		public Title title { get; set; }
		public string external_data { get; set; }
		public Modifier_Options[] modifier_options { get; set; }
		public object display_type { get; set; }
		public string id { get; set; }
	}

	public class Quantity_Info1
	{
		public Quantity1 quantity { get; set; }
	}

	public class Quantity1
	{
		public int max_permitted { get; set; }
		public int min_permitted { get; set; }
	}

	public class Modifier_Options
	{
		public string type { get; set; }
		public string id { get; set; }
	}
}
