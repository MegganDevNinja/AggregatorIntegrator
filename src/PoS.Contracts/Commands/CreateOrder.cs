using NServiceBus;

namespace PoS.Contracts.Commands
{
    public class CreateOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
	}
}
