namespace Kiosk.Contracts.Commands
{
	public class DeclineOrder
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Reference { get; set; } = default!;
	}
}
