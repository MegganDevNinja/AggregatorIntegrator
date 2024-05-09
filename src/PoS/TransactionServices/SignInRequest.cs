using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices
{
	public class SignInRequest
	{
		public string username { get; set; } = default!;
		public string password { get; set; } = default!;
		public string orgname { get; set; } = default!;
	}
}
