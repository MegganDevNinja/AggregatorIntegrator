namespace Common
{
    public static class Constants
    {
	    public static class Endpoints
	    {
		    public const string OrderProcessor = "OrderProcessor";
		    public const string SenderEndpointName = "API";
	    }

		public const string OrdersTableName = "Orders";
		public const string NServiceBusOrdersTable = "NOrders";
	    
        public const string MetricsQueueName = "aggint-monitoring";
        public const string ErrorQueueName = "aggint-error";
        public const string AuditQueueName = "aggint-audit";
        public const string MrDClient = "MrD";
        public const string MrDRSSPClient = "MrDRSSP";
        public const string UberEatsLogin = "UberEatsLogin";
        public const string UberEatsClient = "UberEats";
        public const string OHEICSClient = "OHEICS";
        public const string ApiKey = "ApiKey";
        public const string BoltClient = "Bolt";
    }
}
