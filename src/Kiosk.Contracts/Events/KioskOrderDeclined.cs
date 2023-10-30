namespace Kiosk.Contracts.Events
{
	public class KioskOrderDeclined : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
	}
}
