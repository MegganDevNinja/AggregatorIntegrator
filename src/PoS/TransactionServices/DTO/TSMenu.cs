using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices.DTO
{
	public class TSMenu
	{
		public List<Section> Section { get; set; } = new();
		public List<ComboMeals> ComboMeals { get; set; } = new();
		
	}

	public class Section
	{
		public string Title { get; set; } = default!;
		public IEnumerable<string> ItemNames { get; set; }
	}

	public class ComboMeals
	{
		public string Name { get; set; } = default!;
		public IEnumerable<ComboGroups> ComboGroups { get; set; }
	}

	public class ComboGroups
	{
		public string Name { get; set; } = default!;
		public IEnumerable<ComboMealItems> ComboMealItems { get; set; }
	}

	public class ComboMealItems
	{
		public int MenuRefId { get; set; }
		public string MenuItemName { get; set; } = default!;
		public int Count { get; set; }
		public IEnumerable<Prices> Prices { get; set; }
		public CondimentsGroups CondimentsGroups { get; set; }
	}

	public class Prices
	{
		public int PricingTier { get; set; }
		public decimal Price { get; set; }
	}

	public class Meal
	{
		public string Name { get; set; } = default!;
		public string Description { get; set; } = default!;
		public Prices Price { get; set; } = new();
		//public Condiments Condiments { get; set; } = new();
	}

	public class CondimentsGroups
	{
		public IEnumerable<Condiments> Condiments { get; set; }
	}

	public class Condiments
	{
		public int? CondimentGroupRefId { get; set; }
		public IEnumerable<CondimentRefItems> CondimentRefItems { get; set; } = new();


	}
	public class CondimentRefItems
	{
		public string Name { get; set; }
		public IEnumerable<CondimentItem> CondimentItems { get; set; }
	}

	public class CondimentItem
	{
		public string Name { get; set; }
		public IEnumerable<Prices> Prices { get; set; }
	}
}
