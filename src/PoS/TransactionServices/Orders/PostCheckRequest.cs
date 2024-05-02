using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using PoS.TransactionServices.Menus;

namespace PoS.TransactionServices.Orders
{
	public class PostCheckRequest
	{
		public List<MenuItems> menuItems { get; set; } = new();
		public Header header { get; set; } = new();
		//public List<ComboMeals> comboMeals { get; set; } = new();
	}

	public class Header
	{
		public string orgShortName { get; set; } = default!;
		public string locRef { get; set; } = default!;
		public int rvcRef { get; set; }
		public int orderTypeRef { get; set; }
		public string idempotencyId { get; set; }
		public int checkEmployeeRef { get; set; }

	}

	public class MenuItems
	{
		public int menuItemId { get; set; }
		public string name { get; set; } = default!;
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
	}

	public class ComboMeals
	{
		public int comboMealId { get; set; }
		public List<ComboItem> comboItem { get; set; } = new();
	}

	public class ComboItem
	{
		public int menuItemId { get; set; }
		public string name { get; set; } = default!;
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public int priceSequence { get; set; }
		public decimal total { get; set; }
		public List<Condiments> condiments { get; set; } = new();
	}

	public class Condiments
	{
		public int condimentId { get; set; }
		public string name { get; set; } = default!;
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public decimal total { get; set; }
	}
	
	
}
