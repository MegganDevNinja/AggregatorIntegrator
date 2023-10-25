namespace Kiosk.Contracts.Events
{
	public class KioskOrderConfirmedFailed : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string Error { get; set; } = default!;
	}
}
