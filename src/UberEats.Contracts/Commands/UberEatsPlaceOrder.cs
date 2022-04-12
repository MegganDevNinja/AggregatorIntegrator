using NServiceBus;

namespace UberEats.Contracts.Commands
{
    public class UberEatsPlaceOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
	}
}
