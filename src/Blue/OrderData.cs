using NServiceBus;

namespace Blue
{
    public class OrderData : ContainSagaData
    {
        public string OrderId { get; set; }
    }
}
