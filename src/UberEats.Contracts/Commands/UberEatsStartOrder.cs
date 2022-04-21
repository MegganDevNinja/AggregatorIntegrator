using NServiceBus;

namespace UberEats.Contracts.Commands
{
	[TimeToBeReceived("00:10:00")]
	public class UberEatsStartOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
	}
}
