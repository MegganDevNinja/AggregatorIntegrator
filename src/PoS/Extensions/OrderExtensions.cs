using System.Collections.Generic;
using System.Linq;
using PoS.OHEICS.Order;

namespace PoS.Extensions
{
	public static class OrderExtensions
	{
		public static GetBasketAddMultipleProductsRequest.Containerstatedto[] AsProductModifier(this IList<Contracts.Order.Item> modifiers)
		{
			return modifiers.Where(x => x != null).Select(x => new GetBasketAddMultipleProductsRequest.Containerstatedto
			{
				ProductId = x.ProductId,
				Quantity = x.Quantity,
				ProductModifiers = x.Modifiers?.ToList().AsProductModifier()
			}).ToArray();
		}
	}
}
