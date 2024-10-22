namespace Kiosk.Contracts.Commands
{
	public class ConfirmOrder : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Reference { get; set; } = default!;
	}
}
