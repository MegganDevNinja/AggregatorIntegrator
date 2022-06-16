using System.Collections.Generic;

namespace Common
{
    public class Settings
    {
        public string StorageConnectionString { get; set; } = default!;
        public Dictionary<string, string> UsernamePasswords { get; set; } = default!;
        public List<string> ApiKeys { get; set; } = default!;

		public string OHEICSApplicationId { get; set; } = default!;
		public string OHEICSCultureCode { get; set; } = "en-ZA";
		public string OHEICSAccessKey { get; set; } = default!;
		public string OHEICSUberAccessKey { get; set; } = default!;
		public string OHEICSUberApplicationId { get; set; } = default!;
		public string OHEICSMrDAccessKey { get; set; } = default!;
		public string OHEICSMrDApplicationId { get; set; } = default!;
		public string OHEICSBoltAccessKey { get; set; } = default!;
		public string OHEICSBoltApplicationId { get; set; } = default!;
		public string OHEICSContactEmail { get; set; } = default!;
		public string BoltIntegratorId { get; set; } = default!;
		public string BoltSecretKey { get; set; } = default!;
		public string UberClientId { get; set; } = default!;
		public string UberClientSecret { get; set; } = default!;
		public string MrDUserName { get; set; } = default!;
		public string MrDPassword { get; set; } = default!;
    }
}
