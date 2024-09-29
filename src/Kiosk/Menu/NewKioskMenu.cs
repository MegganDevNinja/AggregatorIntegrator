namespace Kiosk.Menu
{
	
	public class NewKioskMenu
	{
		public string name { get; set; } = default!;
		public string menu_type { get; set; } = default!;
		public List<Menu> menus { get; set; } = new();
		public List<SubMenus> sub_menus { get; set; } = new();
		public List<Items> items { get; set; } = new();
		public List<Options> options { get; set; } = new();
	}

	public class Menu
	{
		public string id { get; set; } = default!;
		public string sku { get; set; } = default!;
		public string name { get; set; } = default!;
		public string image_url { get; set; } = default!;
		public List<string> sub_menus { get; set; } = new();
		public List<string> items { get; set; } = new();
	}

	public class SubMenus
	{
		public string id { get; set; } = default!;
		public string sku { get; set; } = default!;
		public string name { get; set; } = default!;
		public string? image_url { get; set; } = default!;
		public List<string> items { get; set; } = new();
	}

	public class Items
	{
		public string id { get; set; } = default!;
		public string? sku { get; set; } = default!;
		public string name { get; set; } = default!;
		public string print_name { get; set; } = default!;
		public string? image_url { get; set; } = default!;
		public decimal? price { get; set; }
		public List<Options> options { get; set; } = new();
	}

	public class Options
	{
		public string id { get; set; } = default!;
		public string sku { get; set; } = default!;
		public int is_size { get; set; }
		public string? name { get; set; } = default!;
		public string subtitle { get; set; } = default!;
		public string label { get; set; } = default!;
		public bool group_together { get; set; }
		public int minimum_select { get; set; }
		public int maximum_select { get; set; }
		public string? image_url { get; set; } = default!;
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
		public List<string> items { get; set; } = new();
		public List<Options> options { get; set; } = new();
		public List<Addons>? addons { get; set; } = new();
		public List<SideItems>? sides { get; set; } = new();
		public List<DrinkItems>? drinks { get; set; } = new();
	}

	public class Addons
	{
		public string name { get; set; } = default!;
		public int minimum_select { get; set; }
		public int maximum_select { get; set; }

		public List<AddonItems>	items { get; set; } = new();
	}

	public class AddonItems
	{
		public string sku { get; set; } = default!;
		public string name { get; set; } = default!;
		public string image_url { get; set; } = default!;
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
	}

	public class SideItems
	{
		public string id { get; set; } = default!;
		public string sku { get; set; } = default!;
		public string name { get; set; } = default!;
		public string image_url { get; set;} = default!;
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
	}

	public class DrinkItems
	{
		public string id { get; set; } = default!;
		public string sku { get; set; } = default!;
		public string name { get; set; } = default!;
		public string image_url { get; set; } = default!;
		public decimal? price { get; set; }
		public decimal? ordering_price { get; set; }
	}
}



