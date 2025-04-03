
using System;
using NServiceBus;

namespace MrD.Contracts.Commands
{
	public class ConfirmOrder : ICommand
	{
		public string OrderId { get; set; } = default!;
		public Uri NotificationEndpoint { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public bool IsTsStore { get; set; }
		public string OperationID { get; set; } = default!;
	}
}
