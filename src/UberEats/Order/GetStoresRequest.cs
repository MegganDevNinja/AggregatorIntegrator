using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UberEats.Order
{
	public class GetStoresRequest
	{
		public int limit { get; set; }
		public string start_key { get; set; } = default!;
	}
}
