#nullable disable
using System;
using System.Collections.Generic;

namespace Bolt.Menu
{
	public class BoltMenu
	{
		public string provider_id { get; set; }
		public string root_key { get; set; }
		public Dictionary<string, Item> menu { get; set; }
	}

	public class Item
	{
		public string type
		{
			get
			{
				return nameof(boltType);
			}
			set
			{
				_ = Enum.TryParse(value, out BoltType currentType);
				boltType = currentType;
			}
		}
		public BoltType boltType { get; set; }
		public Name[] name { get; set; }
		public string[] children_ids { get; set; }
		public Description[] description { get; set; }
		public float price { get; set; }
		public Image[] images { get; set; }
		public Timetable[] timetables { get; set; }
		public string[] tags { get; set; }
		public string sku { get; set; }
		public Constraints constraints { get; set; }
	}

	public enum BoltType
	{
		menu, dish, category, option_select, option_select_group, option_multi_select, option_multi_select_group, option_counter, option_counter_group
	}

	public class Name
	{
		public string locale { get; set; }
		public string value { get; set; }
	}

	public class Description
	{
		public string locale { get; set; }
		public string value { get; set; }
	}

	public class Timetable
	{
		public int from_seconds_from_midnight { get; set; }
		public int to_seconds_from_midnight { get; set; }
		public int[] weekdays { get; set; }
	}

	public class Image
	{
		public string source_url { get; set; }
	}

	public class Constraints
	{
		public Option_Group_Constraint option_group_constraint { get; set; }
	}

	public class Option_Group_Constraint
	{
		public int min { get; set; }
		public int max { get; set; }
		public int each_max { get; set; }
	}
}
