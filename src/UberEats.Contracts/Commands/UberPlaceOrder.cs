using NServiceBus;

namespace UberEats.Contracts.Commands
{
    public class UberPlaceOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
		public string OperationId { get; set; } = default!;
	}
}
