namespace Kiosk.Contracts.Events
{
	public class KioskOrderConfirmed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
	}
}
