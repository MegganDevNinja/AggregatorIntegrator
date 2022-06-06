using NServiceBus;

namespace AggregatorIntegrator.Contracts.Commands
{
	public class MarkAsComplete : ICommand
	{
		public string OrderId { get; set; } = default!;
	}
}
