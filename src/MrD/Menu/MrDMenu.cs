#nullable disable

using System;
using System.Collections.Generic;
using System.Linq;

namespace MrD.Menu
{
	public class MrDMenu
	{
		public string name { get; set; }
		public string menu_type { get; set; }
		public List<Option> options { get; set; } = new();
		public string has_menu_type { get; set; }
		public List<Section> sections { get; set; } = new();
		public Time_Categories[] time_categories { get; set; } = Array.Empty<Time_Categories>();
		public Addon[] addons { get; set; } = Array.Empty<Addon>();
		public Featured_Items[] featured_items { get; set; } = Array.Empty<Featured_Items>();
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
		private Item i;
		public Option()
		{
			i = new Item(this);
		}
		public string name { get; set; }
		public List<Item> items { get; set; } = new();
		public Business_Identity business_identity { get; set; }
		public string label { get; set; }
		public int minimum_select { get; set; }
		public int orderindex { get; set; }
		public int id { get; set; }
		public string sku { get { return id.ToString(); } set { id = Convert.ToInt32(value); } }
		public int maximum_select { get; set; }
		public float? defaultPrice => items.Where(x => x._default == true).FirstOrDefault()?.fullPrice;
	}

	public class Business_Identity
	{
		public string external { get; set; }
	}

	public class Item
	{
		private Option o;
		public Item(Option op)
		{
			o = op;
		}
		public string name { get; set; }
		public bool _default { get; set; }
		public float fullPrice { get; set; }
		public float price => o.defaultPrice.HasValue ? fullPrice - o.defaultPrice.Value : 0;
		public Availability availability { get; set; } = new();
		public bool visible { get; set; }
		public int orderindex { get; set; }
		public Business_Identity business_identity { get; set; }
		public int id { get; set; }
		public string sku { get { return id.ToString(); } set { id = Convert.ToInt32(value); } }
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
		public Item1[] items { get; set; }
		public Business_Identity business_identity { get; set; }
		public string label { get; set; }
		public int minimum_select { get; set; }
		public int orderindex { get; set; }
		public string price_modifier { get; set; }
		public int id { get; set; }
		public string sku { get { return id.ToString(); } set { id = Convert.ToInt32(value); } }
		public int maximum_select { get; set; }
	}

	public class Item1
	{
		public int variant_id { get; set; }
		public bool send_down_options { get; set; }
		public int id { get; set; }
		public int sku { get { return id; } set { id = value; } }
		public int orderindex { get; set; }
		public bool send_down_extras { get; set; }
	}

	public class Section
	{
		public string name { get; set; }
		public List<Item2> items { get; set; } = new();
		public Business_Identity business_identity { get; set; }
		public Availability availability { get; set; } = new();
		public bool visible { get; set; }
		public int orderindex { get; set; }
		public int id { get; set; }
		public string sku { get { return id.ToString(); } set { id = Convert.ToInt32(value); } }
		public Option1[] options { get; set; } = Array.Empty<Option1>();
	}

	public class Item2
	{
		public string name { get; set; }
		public Media media { get; set; }
		public Business_Identity business_identity { get; set; }
		public int id { get; set; }
		public string sku { get { return id.ToString(); } set { id = Convert.ToInt32(value); } }
		public bool visible { get; set; }
		public bool featured { get; set; }
		public int orderindex { get; set; }
		public List<Variant> variants { get; set; } = new();
		public Availability availability { get; set; } = new();
		public string description { get; set; }
		public Option1[] options { get; set; } = Array.Empty<Option1>();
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
		public Availability availability { get; set; } = new();
		public bool visible { get; set; }
		public int id { get; set; }
		public string sku { get { return id.ToString(); } set { id = Convert.ToInt32(value); } }
		public Business_Identity business_identity { get; set; }
		public List<Option1> options { get; set; } = new();
	}

	public class Option1
	{
		public string name { get; set; }
		public int id { get; set; }
		public int sku { get { return id; } set { id = value; } }
	}
}
