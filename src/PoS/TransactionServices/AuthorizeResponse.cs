using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices
{
	public class AuthorizeResponse
	{
		public string status { get; set; } = default!;
		public string message { get; set; } = default!;
		public string code { get; set; } = default!;
	}
}
