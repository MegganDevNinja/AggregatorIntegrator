using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Newtonsoft.Json;

namespace UberEats.Menu
{
	public class UberEatsMenu
	{
		public List<Item> items { get; set; } = new();
		public Display_Options display_options { get; set; } = new();
		public List<Menu> menus { get; set; } = new();
		public List<Category> categories { get; set; } = new();
		public List<Modifier_Groups> modifier_groups { get; set; } = new();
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
		public string? external_data { get; set; } = default!;
		public Modifier_Group_Ids modifier_group_ids { get; set; } = new();
		public Price_Info price_info { get; set; }

		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public Visibility_Info? visibility_info { get; set; }

		public Tax_Info tax_info { get; set; }
		public string? image_url { get; set; } = default!;
		public bool is_breakfast { get; set; }
		public bool is_limited { get; set; }
	}

	public class Visibility_Info
	{
		public List<Visibility_Hours> hours { get; set; }
	}

	public class Visibility_Hours
	{
		public List<Hours_Of_Week> hours_of_week { get; set; }
	}

	public class Hours_Of_Week
	{
		public string day_of_week { get; set; }
		public List<Time_Period> time_periods { get; set; }
	}

	public class Time_Period
	{
		public string start_time { get; set; } = default!;
		public string? end_time { get; set; } = default!;
	}

	public class Description
	{
		public Dictionary<string, string> translations { get; set; } = new();
	}

	public class Translations
	{
		public Dictionary<string, string> en_us { get; set; } = new();
	}

	public class Title
	{
		public string TitleValue => translations.FirstOrDefault().Value;

		public Dictionary<string, string> translations { get; set; } = new();
	}

	public class Quantity_Info
	{
		public QuantityConstraint quantity { get; set; }
		public QuantityConstraintOverride[] overrides { get; set; }
	}
	public class QuantityConstraint
	{
		public int min_permitted { get; set; }
		public int max_permitted { get; set; }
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
		public List<string> ids { get; set; } = new();
	}

	public class Price_Info
	{
		public int price { get; set; }
		public PriceOverride[] overrides { get; set; }

		public decimal FormattedPrice => decimal.Parse(price.ToString("F2"));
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
		public List<Service_Availability> service_availability { get; set; } = new();
		public List<string> category_ids { get; set; } = new();
		public string id { get; set; }
		public Title title { get; set; }
	}

	public class Service_Availability
	{
		public List<Time_Periods> time_periods { get; set; } = new();
		public string day_of_week { get; set; }
	}

	public class Time_Periods
	{
		public string start_time { get; set; }
		public string end_time { get; set; }
	}

	public class Category
	{
		public List<Entity> entities { get; set; } = new();
		public string id { get; set; }
		public Title title { get; set; }
		public int? order_index { get; set; }
	}

	public class Entity
	{
		public string type { get; set; }
		public string id { get; set; }
		public bool is_breakfast { get; set; }
		public bool is_limited { get; set; }
	}

	public class Modifier_Groups
	{
		public Quantity_Info1 quantity_info { get; set; }
		public Title title { get; set; }
		public string external_data { get; set; }
		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public List<Modifier_Options> modifier_options { get; set; } = new();
		public object display_type { get; set; }
		public string id { get; set; }
		public bool IsAddonModifier => title.TitleValue.Contains("Choose your size", StringComparison.OrdinalIgnoreCase);
		public bool IsMandatoryModifierGroup =>
					!string.IsNullOrEmpty(title.TitleValue) &&
					!IsAddonModifier &&
					(
						title.TitleValue.Contains("Modify your", StringComparison.OrdinalIgnoreCase) ||
						title.TitleValue.Contains("What would you like to remove", StringComparison.OrdinalIgnoreCase)
						|| (id.Contains("King Jr 4pc Chicken Nugget") && title.TitleValue.Contains("dip"))

					);
		public bool IsSideModifierGroup { get; set; }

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

	public class UberEatsVariant
	{
		public Item Item { get; set; } = new();
		public List<Modifier_Groups> ModifierGroups { get; set; } = new();
		public List<Item> ModifierItems { get; set; } = new();
	}
}
