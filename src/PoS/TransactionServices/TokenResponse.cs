using System;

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
		public DateTime ExpiryDate { get; set; }

		public bool IsExpired => DateTime.UtcNow.Date >= (ExpiryDate.Date - TimeSpan.FromDays(1));

		public void InitializeExpiryDate()
		{
			ExpiryDate = DateTime.UtcNow.AddSeconds(expires_in);
		}
	}
}
