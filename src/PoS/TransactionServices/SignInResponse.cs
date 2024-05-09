using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices
{
	public class SignInResponse
	{
		public string nextOp { get; set; } = default!;
		public string success { get; set; } = default!;
		public string redirectUrl { get; set; } = default!;
		public string status { get; set; } = default!;
		public string message { get; set; } = default!;
		public string code { get; set; } = default!;
	}
}
