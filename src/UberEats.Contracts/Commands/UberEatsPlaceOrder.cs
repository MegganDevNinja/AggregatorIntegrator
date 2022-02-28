using NServiceBus;

namespace UberEats.Contracts.Commands
{
    public class UberEatsPlaceOrder : ICommand
    {
        public string Id { get; set; } = default!;
	}
}
