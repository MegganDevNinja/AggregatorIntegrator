using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices
{
	public class TokenRequest
	{
		public string scope { get; set; } = default!;
		public string grant_type { get; set; } = default!;
		public string client_id { get; set; } = default!;
		public string refresh_token { get; set; } = default!;
		public string code { get; set; } = default!;
		public string code_verifier { get; set; } = default!;
	}
}
