using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices.Menus
{
	public class MenuSummariesResponse
	{
		public Items[] items { get; set; }
		public string status { get; set; } = default!;
		public string message { get; set; } = default!;
		public string code { get; set; } = default!;

		public class Items
		{
			public string menuId { get; set; } = default!;
			public string name { get; set; } = default!;
			public string orgShortName { get; set; } = default!;
			public string locRef { get; set; } = default!;
			public string rvcRef { get; set; } = default!;
		}
	}
}
