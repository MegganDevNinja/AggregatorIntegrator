using NServiceBus;

namespace AggregatorIntegrator.Contracts.Commands
{
	public class AbortOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
	}
}
