namespace Kiosk.Contracts.Commands
{
	public class KioskPlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public bool IsTsStore { get; set; } = default;
	}
}
