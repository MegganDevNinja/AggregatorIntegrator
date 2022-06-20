#nullable disable

namespace MrD.Menu
{
	public class MrDMenu
	{
		public Time_Categories[] time_categories { get; set; }
		public string name { get; set; }
		public string menu_type { get; set; }
		public Option[] options { get; set; }
		public string has_menu_type { get; set; }
		public Featured_Items[] featured_items { get; set; }
		public Addon[] addons { get; set; }
		public Section[] sections { get; set; }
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
		public Item[] items { get; set; }
		public Business_Identity business_identity { get; set; }
		public string label { get; set; }
		public int minimum_select { get; set; }
		public int orderindex { get; set; }
		public int id { get; set; }
		public int maximum_select { get; set; }
	}

	public class Business_Identity
	{
		public string external { get; set; }
	}

	public class Item
	{
		public string name { get; set; }
		public bool _default { get; set; }
		public float price { get; set; }
		public Availability availability { get; set; }
		public bool visible { get; set; }
		public int orderindex { get; set; }
		public Business_Identity business_identity { get; set; }
		public int id { get; set; }
	}

	public class Availability
	{
		public string status { get; set; }
		public string description { get; set; }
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
	}

	public class Addon
	{
		public string name { get; set; }
		public Item1[] items { get; set; }
		public Business_Identity business_identity { get; set; }
		public string label { get; set; }
		public int minimum_select { get; set; }
		public int orderindex { get; set; }
		public string price_modifier { get; set; }
		public int id { get; set; }
		public int maximum_select { get; set; }
	}

	public class Item1
	{
		public int variant_id { get; set; }
		public bool send_down_options { get; set; }
		public int id { get; set; }
		public int orderindex { get; set; }
		public bool send_down_extras { get; set; }
	}

	public class Section
	{
		public string name { get; set; }
		public Item2[] items { get; set; }
		public Business_Identity business_identity { get; set; }
		public Availability availability { get; set; }
		public bool visible { get; set; }
		public int orderindex { get; set; }
		public int id { get; set; }
		public Option1[] options { get; set; }
	}

	public class Item2
	{
		public string name { get; set; }
		public Media media { get; set; }
		public Business_Identity business_identity { get; set; }
		public int id { get; set; }
		public bool visible { get; set; }
		public bool featured { get; set; }
		public int orderindex { get; set; }
		public Variant[] variants { get; set; }
		public Availability availability { get; set; }
		public string description { get; set; }
		public Option1[] options { get; set; }
		public bool collect_only { get; set; }
	}

	public class Media
	{
		public string raw_image { get; set; }
		public string filename { get; set; }
		public string base_url { get; set; }
		public string mime_type { get; set; }
		public string provider { get; set; }
	}

	public class Variant
	{
		public string name { get; set; }
		public bool _default { get; set; }
		public float price { get; set; }
		public Availability availability { get; set; }
		public bool visible { get; set; }
		public int id { get; set; }
		public Business_Identity business_identity { get; set; }
		public Option1[] options { get; set; }
	}

	public class Option1
	{
		public string name { get; set; }
		public int id { get; set; }
	}
}
