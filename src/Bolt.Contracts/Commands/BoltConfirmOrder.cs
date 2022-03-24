using NServiceBus;

namespace Bolt.Contracts.Commands
{
    public class BoltConfirmOrder : ICommand
    {
	    public string OrderId { get; set; } = default!;
    }
}
