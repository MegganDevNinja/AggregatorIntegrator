using System;
using NServiceBus;

namespace MrD.Contracts.Commands
{
    public class DeclineOrder : ICommand
    {
        public string OrderId { get; set; } = default!;

        public Uri NotificationEndpoint { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string Error { get; set; } = default!;
    }

}
