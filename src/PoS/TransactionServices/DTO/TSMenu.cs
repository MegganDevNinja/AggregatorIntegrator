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
		public List<string> ItemNames { get; set; } = new();
	}

	public class ComboMeals
	{
		public string Name { get; set; } = default!;
		public List<ComboGroups> ComboGroups { get; set; } = new();
	}

	public class ComboGroups
	{
		public string Name { get; set; } = default!;
		public List<ComboMealItems> ComboMealItems { get; set; } = new();
	}

	public class ComboMealItems
	{
		public int MenuRefId { get; set; }
		public string MenuItemName { get; set; } = default!;
		public int Count { get; set; }
		public List<Prices> Prices { get; set; } = new();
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
		public List<Condiments> Condiments { get; set; } = new();
	}

	public class Condiments
	{
		public int? CondimentGroupRefId { get; set; }
		public List<CondimentRefItems> CondimentRefItems { get; set; } = new();


	}
	public class CondimentRefItems
	{
		public string Name { get; set; }
		public List<CondimentItem> CondimentItems { get; set; }
	}

	public class CondimentItem
	{
		public string Name { get; set; }
		public List<Prices> Prices { get; set; } = new();
	}
}
