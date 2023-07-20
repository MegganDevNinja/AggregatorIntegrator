using NServiceBus;

namespace AggregatorIntegrator.Sagas
{
    public class MrDData : ContainSagaData
    {
        public string OrderId { get; set; } = default!;
	}
}
