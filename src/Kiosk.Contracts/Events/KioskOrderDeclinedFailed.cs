namespace Kiosk.Contracts.Events
{
	public class KioskOrderDeclinedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Error { get; set; } = default!;
	}
}
