using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices.Menus
{
	public class MenuSummariesRequest
	{
		public string OrgShortName { get; set; } = default!;
		public string LocRef { get; set; } = default!;
		public string RvcRef { get; set; } = default!;
	}
}
