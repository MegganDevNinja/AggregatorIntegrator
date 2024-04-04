using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices.Orders
{
	public class PostCheckRequest
	{
		public List<ComboMeals> comboMeals { get; set; } = new();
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
