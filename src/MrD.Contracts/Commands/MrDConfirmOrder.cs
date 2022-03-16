using NServiceBus;

namespace MrD.Contracts.Commands
{
    public class MrDConfirmOrder : ICommand
    {
        public string OrderId { get; set; } = default!;
        public string StoreId { get; set; } = default!;
    }
}
