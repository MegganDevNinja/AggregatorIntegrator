namespace PoS
{
	internal static class Endpoints
	{
		internal static Endpoint StartSession = new()
		{
			MethodName = "StartSession",
			ServiceName = "SecurityService"
		};
		internal static Endpoint GetMenuAndStartOrder = new()
		{
			MethodName = "GetMenuAndStartOrder",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetCategoryAndStartOrder = new()
		{
			MethodName = "GetCategoryAndStartOrder",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetBasketAddProduct = new()
		{
			MethodName = "GetBasketAddProduct",
			ServiceName = "OrderService"
		};
		internal static Endpoint CalculateTotal = new()
		{
			MethodName = "CalculateTotal",
			ServiceName = "PaymentService"
		};
		internal static Endpoint PlaceOrder = new()
		{
			MethodName = "PlaceOrder",
			ServiceName = "PaymentService"
		};
	}
}
