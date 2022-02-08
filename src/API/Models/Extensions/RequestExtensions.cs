using Bolt.Contracts.Commands;
using CSharpFunctionalExtensions;
using MrD.Contracts.Commands;
using System.Linq;
using static MrD.Contracts.Commands.MrDPlaceOrder;

namespace API.Models.Extensions
{
    public static class RequestExtensions
    {
        public static Result<MrDPlaceOrder> AsOrder(this MrDOrderRequest request)
        {
            return new MrDPlaceOrder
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

        public static Result<BoltPlaceOrder> AsOrder(this BoltOrderRequest request)
        {
            return new BoltPlaceOrder
            {

            };
        }
    }
}
