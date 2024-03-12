using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices
{
	public class AuthorizeRequest
	{
		public string response_type { get; set; } = default!;
		public string client_id { get; set; } = default!;
		public string state { get; set; } = default!;
		public string redirect_uri { get; set; } = default!;
		public string scope { get; set; } = default!;
		public string code_challenge { get; set; } = default!;
		public string code_challenge_method { get; set; } = default!;
		
	}
}
