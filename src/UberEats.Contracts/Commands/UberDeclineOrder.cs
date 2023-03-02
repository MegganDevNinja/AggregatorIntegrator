
using NServiceBus;

namespace UberEats.Contracts.Commands
{
	public class UberDeclineOrder: ICommand
	{
		public string OrderId { get; set; } = default!;
	}
}
