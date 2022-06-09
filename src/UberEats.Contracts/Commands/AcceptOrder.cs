using NServiceBus;

namespace UberEats.Contracts.Commands
{
	public class AcceptOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
	}
}
