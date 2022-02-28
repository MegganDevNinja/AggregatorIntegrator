using NServiceBus;

namespace UberEats.Contracts.Commands
{
    public class GetUberEatsOrder : ICommand
    {
        public string Id { get; set; } = default!;
	}
}
