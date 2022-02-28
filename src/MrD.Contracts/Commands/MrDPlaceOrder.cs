using NServiceBus;

namespace MrD.Contracts.Commands
{
    public class MrDPlaceOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
	}
}
