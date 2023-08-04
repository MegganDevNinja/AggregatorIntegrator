using NServiceBus;

namespace UberEats.Saga
{
    public class UberEatsData : ContainSagaData
    {
        public string OrderId { get; set; } = default!;
	}
}
