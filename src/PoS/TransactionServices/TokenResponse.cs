using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices
{
	public class TokenResponse
	{
		public string access_token { get; set; } = default!;
		public string id_token { get; set; } = default!;
		public string token_type { get; set; } = default!;
		public int expires_in { get; set; } = default!;
		public string refresh_token { get; set; } = default!;
		public string status { get; set; } = default!;
		public string message { get; set; } = default!;
		public string code { get; set; } = default!;
		public DateTime ExpiryDate => DateTime.UtcNow.AddSeconds(expires_in);
	}
}
