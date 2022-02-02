using AggregatorIntegrator.Contracts.Commands;
using CSharpFunctionalExtensions;
using System.Linq;
using static AggregatorIntegrator.Contracts.Commands.PlaceOrder;

namespace API.Models.Extensions
{
    public static class RequestExtensions
    {
        public static Result<PlaceOrder> AsOrder(this MrDOrderRequest request)
        {
            return new PlaceOrder
            {
                Id = request.Id,
                OrderType = request.Type,
                Notes = request.Notes,
                AggregatorEndpoint = request.NotificationEndpoint,
                StoreId = request.StoreId,
                Total = request.Total,
                Items = request.Items.Select(x => new Item
                {
                    Price = x.Price,
                    Quantity = x.Quantity,
                    Sku = x.Sku
                }).ToList()
            };
        }
    }
}
