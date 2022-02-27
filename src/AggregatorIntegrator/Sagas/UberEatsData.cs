using NServiceBus;

namespace AggregatorIntegrator.Sagas
{
    public class UberEatsData : ContainSagaData
    {
        public string OrderId { get; set; } = default!;
	}
}
