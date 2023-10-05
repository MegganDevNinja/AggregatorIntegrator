using NServiceBus;

namespace PoS.Contracts.Events
{
	public class OrderPrepared : IEvent
	{
		public string OrderId { get; set; } = default!;
		public string DisplayId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public string SessionId { get; set; } = default!;
		public float BasketTotal { get; set; }
		public int PaymentOptionsId { get; set; }
		public string OperationId { get; set; } = default!;
	}
}
