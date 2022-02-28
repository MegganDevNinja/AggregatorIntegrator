using NServiceBus;

namespace Bolt.Contracts.Commands
{
    public class BoltRejectOrder : ICommand
    {
	    public string OrderId { get; set; } = default!;
    }
}
