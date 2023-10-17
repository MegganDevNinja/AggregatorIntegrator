using System;
using NServiceBus;

namespace MrD.Contracts.Commands
{
	public class KioskPlaceOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public Uri NotificationEndpoint { get; set; } = default!;
		public string StoreId { get; set; } = default!;
	}
}
