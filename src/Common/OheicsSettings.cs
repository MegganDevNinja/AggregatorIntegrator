namespace Common
{
	public class OheicsSettings
	{
		public string CultureCode { get; set; } = "en-ZA";
		public string ApiEndpoint { get; set; }  
		public string UberAccessKey { get; set; } = default!;
		public string UberApplicationId { get; set; } = default!;
		public string MrDAccessKey { get; set; } = default!;
		public string MrDApplicationId { get; set; } = default!;
		public string BoltAccessKey { get; set; } = default!;
		public string BoltApplicationId { get; set; } = default!;
		public string ContactEmail { get; set; } = default!;
		public string KioskApplicationId { get; set; } = default!;
		public string KioskAccessKey { get; set; } = default!;	
	}
}
