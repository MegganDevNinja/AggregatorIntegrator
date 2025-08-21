namespace Common
{
	public class ApiClientSettings
	{
		public string Id { get; set; }
		public string Secret { get; set; }
		public string ApiEndpoint { get; set; }
		public string XApiKey { get; set; }
		public string AuthenticationHeader { get; set; }
		public string ClientId { get; set; }
		public string Username { get; set; }
		public string Password { get; set; }
		public string CodeVerifier { get; set; }
		public string CodeChallenge { get; set; }
		public string OrgShortName { get; set; }
		public string ResetPasswordUrl { get; set; }
		public string ResetPasswordLogicAppUrl { get; set; }
		public string FailedNotificationEmailLogicAppUrl { get; set; }
		public string PriceUpdateLogicAppUrl { get; set; }
		public bool IgnoreTSFlag { get; set; }

	}
}
