namespace Kiosk.Contracts.Commands
{
	public class ConfirmOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Reference { get; set; } = default!;
		public string OperationID { get; set; } = default!;
	}
}
