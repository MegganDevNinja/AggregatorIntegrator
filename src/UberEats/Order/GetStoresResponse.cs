using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UberEats.Order
{
	public class GetStoresResponse
	{
		public string next_key { get; set; } = default!;
		public Store[] stores { get; set; } = default!;
	}
}
