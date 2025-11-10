namespace API.Models
{
    public class BoltUserInfo
    {
        public string user_id { get; set; } = default!;
		public string? partial_name { get; set; }
        public string partial_phone { get; set; } = default!;
		public string? first_name { get; set; }
        public string? last_name { get; set; }
        public string? phone { get; set; }
        public string? email { get; set; }
    }
}
