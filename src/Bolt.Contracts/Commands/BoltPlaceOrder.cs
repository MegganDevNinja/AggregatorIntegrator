using NServiceBus;

namespace Bolt.Contracts.Commands
{
    public class BoltPlaceOrder : ICommand
    {
	    public string OrderId { get; set; } = default!;
	}
}
