using NServiceBus;

namespace MrD.Contracts.Commands
{
    public class MrDAcceptOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
    }
}
