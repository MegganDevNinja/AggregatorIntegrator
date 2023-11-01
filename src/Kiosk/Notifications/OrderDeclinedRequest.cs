using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kiosk.Notifications
{
	public class OrderDeclinedRequest
	{
		public DeclinedRequest[] DeclinedRequest { get; set; }
	}

	public class DeclinedRequest
	{
		public string reference { get; set; } = default!;
		public string order_number { get; set; } = default!;
		public string status { get; set; } = default!;
	}
}
