using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using PoS.TransactionServices.Menus;

namespace PoS.TransactionServices.Orders
{
	public class PostCheckRequest
	{
		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public List<MenuItems> menuItems { get; set; } = new();

		public Header header { get; set; } = new();
		public List<Tenders> tenders { get; set; }
		public List<Extensions> extensions { get; set; } = new();
		
		[JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
		public List<ComboMeals> comboMeals { get; set; } = new();
	}

	public class Header
	{
		public string orgShortName { get; set; } = default!;
		public string locRef { get; set; } = default!;
		public int rvcRef { get; set; }
		public int orderTypeRef { get; set; }
		public string idempotencyId { get; set; }
		public int checkEmployeeRef { get; set; }
		public string checkRef { get; set; } = default!;
		public int checkNumber { get; set; } = default!;
		public string checkName { get; set; } = default!;
		public int guestCount { get; set; }

	}

	public class MenuItems
	{
		public int menuItemId { get; set; }
		public string name { get; set; } = default!;
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public int definitionSequence { get; set; }
		public List<Condiments> condiments { get; set; } = new();
		public List<Extensions> extensions { get; set; } = new();
	}

	public class ComboMeals
	{
		public int comboMealId { get; set; }
		public ComboItem comboItem { get; set; } = new();
		public MainItem mainItem { get; set; } = new();
		public List<SideItems> sideItems { get; set; } = new();
		public List<Extensions> extensions { get; set; } = new();
	}

	public class ComboItem
	{
		public int menuItemId { get; set; }
		public string name { get; set; } = default!;
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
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

	public class Extensions
	{
		public string displayName { get; set; } = default!;
		public List<string> options = new();
	}

	public class Tenders
	{
		public int tenderid { get; set; }
		public string name { get; set; }
		public decimal total { get; set; }
		public double chargeddiptotal { get; set; }
		public string referencetext { get; set; } = default!;

	}

	public class MainItem
	{
		public int menuItemId { get; set; }
		public string name { get; set; } 
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public decimal total { get; set; }
		public List<Condiments> condiments = new();
	}

	public class SideItems
	{
		public int menuItemId { get; set; }
		public string name { get; set; }
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public decimal total { get; set; }
		public List<Condiments> condiments = new();
	}
	
}
