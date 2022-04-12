using NServiceBus;

namespace UberEats.Contracts.Commands
{
	public class UberEatsStartOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
	}
}
