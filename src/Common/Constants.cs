namespace Common
{
    public static class Constants
    {
	    public static class Endpoints
	    {
		    public const string OrderProcessor = "OrderProcessor";
			public const string MrDProcessor = "MrDProcessor";
			public const string UberEatsProcessor = "UberEatsProcessor";
		    public const string SenderEndpointName = "API";
			public const string Tracing = "TracingProcessor";
			public const string KioskProcessor = "KioskProcessor";
			public const string KioskOrderProcessor = "KioskOrderProcessor";

		}

		public const string OrdersTableName = "orders";
		public const string NServiceBusOrdersTable = "norders";
		public const string StoresTableName = "oheicsstores";
	    
        public const string MetricsQueueName = "aggint-monitoring";
        public const string ErrorQueueName = "aggint-error";
        public const string AuditQueueName = "aggint-audit";
		public const string MrDClient = "MrD";
        public const string MrDRSSPClient = "MrDRSSP";
		public const string MrDRSSPMenuClient = "MrDRSSPMenu";
		public const string UberEatsLogin = "UberEatsLogin";
        public const string UberEatsClient = "UberEats";
        public const string OHEICSClient = "OHEICS";
        public const string ApiKey = "ApiKey";
        public const string BoltClient = "Bolt";
		public const string KioskClient = "Kiosk";
		public const string TransactionServiceClient = "TransactionService";
		public const string TransationServiceAuthClient = "TransactionServiceAuth";
		public const string KioskMetricsQueueName = "aggint-kiosk-monitoring";
		public const string KioskErrorQueueName = "aggint-kiosk-error";
		public const string KioskAuditQueueName = "aggint-kiosk-audit";

		public const int KioskCashPaymentOption = 420;

		public const string ResponseType = "code";
		public const string TSScope = "openid";
		public const string CodeChallengeMethod = "S256";
		public const string AuthCodeGrantType = "authorization_code";
		public const string TokenGrantType = "refresh_token";
		public const string SimphonyOrgShortName = "Simphony-OrgShortName";
		public const string SimphonyLocRef = "Simphony-LocRef";
		public const string SimphonyRvcRef = "Simphony-RvcRef";
		public const string TokenType = "Bearer";
		public const string TSPasswordName = "TSPassword";
		public const string LookUpBlobContainerName = "lookup";
		public const string PasswordResetEnabled = "PasswordResetEnabled";

		public const string MainItemCondimentsIdentifier = "/001";
		public const string SideItemCondimentsIdentifier = "/002";
		public const string OptionsUniqunessIdentifier = "/*";
		public const string MainItemIdentifier = "--M";
		public const string UpcomingPromos = "Upcoming Promos";
		public const string Default = "Default";

		public const string TableEntitySeperator = "|";
	}
}
