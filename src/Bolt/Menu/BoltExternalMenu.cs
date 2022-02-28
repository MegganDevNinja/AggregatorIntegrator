namespace Bolt.Menu
{
    internal class BoltExternalMenu
    {
        public string provider_id { get; set; } = default!;
		public string root_key { get; set; } = default!;
		public BoltMenuItem menu { get; set; } = default!;
	}
}
