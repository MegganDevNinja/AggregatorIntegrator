using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kiosk.Notifications
{
	public class OrderConfirmedRequest
	{
		public ConfirmedRequest[] ConfirmedRequest { get; set; }
	}

	public class ConfirmedRequest
	{
		public string reference { get; set; } = default!;
		public string order_number { get; set; } = default!;
		public string status { get; set; } = default!;
	}
}
