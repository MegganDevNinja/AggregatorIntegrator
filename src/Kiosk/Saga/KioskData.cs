using System;
using NServiceBus;

namespace Kiosk.Saga
{
    public class KioskData : ContainSagaData
    {
        public string OrderId { get; set; } = default!;
		public string StoreId { get; set; } = default!;
		public Uri NotificationEndpoint { get; set; } = default!;
	}
}
