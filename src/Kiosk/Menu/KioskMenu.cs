using Newtonsoft.Json;

namespace Kiosk.Menu
{
	public class KioskMenu
	{
		public string name { get; set; }
		public string menu_type { get; set; }
		public List<Option> options { get; set; } = new();
		public string has_menu_type { get; set; }
		public List<Section> sections { get; set; } = new();
		public Time_Categories[] time_categories { get; set; } = Array.Empty<Time_Categories>();
		public List<Addon> addons { get; set; } = new();
		public Featured_Items[] featured_items { get; set; } = Array.Empty<Featured_Items>();
		public List<Section> variants { get; set; } = new();
		public List<string> condiments_checklist { get; set; } = new();
	}

	public class Time_Categories
	{
		public string description { get; set; }
		public Applicable_Times[] applicable_times { get; set; }
		public int id { get; set; }
		public string name { get; set; }
	}

	public class Applicable_Times
	{
		public string duration { get; set; }
		public Start start { get; set; }
		public End end { get; set; }
		public string recurrance_rule { get; set; }
		public int id { get; set; }
	}

	public class Start
	{
		public int hour { get; set; }
		public int minute { get; set; }
	}

	public class End
	{
		public int hour { get; set; }
		public int minute { get; set; }
	}

	public class Option
	{
		public string name { get; set; }
		public List<Item> items { get; set; } = new();
		public string label { get; set; }
		public int minimum_select { get; set; }
		public int orderindex { get; set; }
		public int id { get; set; }
		public string sku { get; set; }
		public int maximum_select { get; set; }
	}
	public class Availability
	{
		public string status { get; set; } = "visible";
		public string description { get; set; } = "Available";
		public string visibility_timeframe { get; set; }
		public Last_Updated last_updated { get; set; }
		public Availability_Timespan availability_timespan { get; set; }
	}

	public class Last_Updated
	{
		public int updated_at_ts { get; set; }
		public string new_value { get; set; }
		public string user_name { get; set; }
		public string old_value { get; set; }
		public int user_id { get; set; }
	}

	public class Availability_Timespan
	{
		public string end_date { get; set; }
	}

	public class Featured_Items
	{
		public int[] items { get; set; }
		public string type { get; set; }
		public int id { get; set; }
		public int sku { get { return id; } set { id = value; } }
	}

	public class Addon
	{
		public string name { get; set; }
		public List<AddonItem> items { get; set; } = new();
		public string label { get; set; }
		public int minimum_select { get; set; }
		public int orderindex { get; set; }
		public string price_modifier { get; set; }
		public int id { get; set; }
		public string sku { get; set; }
		public int maximum_select { get; set; }
		public List<Option> options { get; set; }
	}

	public class AddonItem
	{
		public string name { get; set; }
		public int variant_id { get; set; }
		public bool send_down_options { get; set; }
		public int id { get; set; }
		public string sku { get; set; }
		public int orderindex { get; set; }
		public bool send_down_extras { get; set; }
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
		public List<Option> options { get; set; }
	}

	public class Section
	{
		public string name { get; set; }
		public string image_url { get; set; }
		public List<MenuSubCategory> sub_categories { get; set; } = new();
		public List<Item> items { get; set; } = new();
		public Availability availability { get; set; } = new();
		public bool visible { get; set; }
		public int orderindex { get; set; }
		public int id { get; set; }
		public string sku { get; set; }
		public List<Option> options { get; set; }
	}

	public class MenuSubCategory
	{
		public string sub_category_name { get; set; }
		public string image_url { get; set; }
		public List<Item> items { get; set; } = new();
	}

	public class Item
	{
		public string name { get; set; }
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
		[JsonProperty("default")]
		public bool _default { get; set; }
		public bool has_identical_display { get; set; }
		public string image_url { get; set; }
		public int id { get; set; }
		public string sku { get; set; }
		public bool visible { get; set; }
		public bool featured { get; set; }
		public int orderindex { get; set; }
		public List<KioskVariant> variants { get; set; } = new();
		public Availability availability { get; set; } = new();
		public string description { get; set; }
		public List<Option> options { get; set; } = new();
		public List<MealOptions> mealOptions { get; set; }
		public bool collect_only { get; set; }
		public bool has_sub_menu { get; set; } = default;
		public bool has_multiplier { get; set; }
	}

	public class MealOptions
	{
		public int id { get; set; }
		public string sku { get; set; }
		public string name { get; set; }
		public string subtitle { get; set; } = default!;
		public string image_url { get; set; }
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
		public string print_name { get; set; }
		public List<OptionReference> options { get; set; }

	}

	public class KioskVariant
	{
		public string name { get; set; }
		public string subtitle { get; set; } = default!;
		public bool _default { get; set; }
		public bool has_identical_display { get; set; }
		public decimal? price { get; set; } = new();
		public decimal? ordering_price { get; set; }
		public Availability availability { get; set; } = new();
		public bool visible { get; set; }
		public int id { get; set; }
		public string sku { get; set; }
		public string image_url { get; set; }
		public string print_name { get; set; }
		public List<OptionReference> options { get; set; } = new();

		public List<AddOnReference> addons { get; set; } = new();
		public int orderindex { get; set; }
	}

	public class AddOnReference
	{
		public AddOnReference(Addon addon)
		{
			id = addon.id;
			name = addon.name;
		}
		public int id { get; set; }
		public string name { get; set; }
	}

	public class OptionReference
	{
		public OptionReference() { }

		public OptionReference(Option option)
		{
			name = option.name;
			id = option.id;
		}
		public string name { get; set; }
		public int id { get; set; }

		public static implicit operator OptionReference(Option option) => new(option);

	}
}
