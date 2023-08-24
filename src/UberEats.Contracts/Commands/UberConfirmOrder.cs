
using NServiceBus;

namespace UberEats.Contracts.Commands
{
	public class UberConfirmOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
	}
}
