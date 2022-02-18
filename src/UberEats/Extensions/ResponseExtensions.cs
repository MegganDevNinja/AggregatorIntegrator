using UberEats.Order;

namespace UberEats.Extensions
{
    internal static class ResponseExtensions
    {
        internal static AggregatorIntegrator.Contracts.Order AsOrder(this GetDetailsResponse response)
        {
            return new AggregatorIntegrator.Contracts.Order
            {

            };
        }
    }
}
