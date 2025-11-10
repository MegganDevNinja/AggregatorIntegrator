using NServiceBus;

namespace UberEats.Contracts.Commands
{
    public class RetrieveOrder : ICommand
    {
        public string Id { get; set; } = default!;
	}
}
