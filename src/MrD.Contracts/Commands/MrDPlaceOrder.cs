using System;
using NServiceBus;

namespace MrD.Contracts.Commands
{
	public class MrDPlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public Uri NotificationEndpoint { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public bool IsTsStore { get; set; } = default;
	}
}
