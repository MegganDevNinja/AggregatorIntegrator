using NServiceBus;

namespace Bolt.Contracts.Commands
{
	internal class BoltCancelOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
	}
}
