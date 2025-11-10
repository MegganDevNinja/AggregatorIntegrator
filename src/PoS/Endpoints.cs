namespace PoS
{
	internal static class Endpoints
	{
		internal static Endpoint StartSession = new()
		{
			MethodName = "StartSession",
			ServiceName = "SecurityService"
		};
		internal static Endpoint ResetSessionOrderDetails = new()
		{
			MethodName = "ResetSessionOrderDetails",
			ServiceName = "OrderService",
		};
		internal static Endpoint GetClientOrderTypes = new()
		{
			MethodName = "GetClientOrderTypes",
			ServiceName = "StoreService"
		};
		internal static Endpoint GetMenuAndStartOrder = new()
		{
			MethodName = "GetMenuAndStartOrder",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetLocalisationConfiguration = new()
		{
			MethodName = "GetLocalisationConfigurations",
			ServiceName = "ConfigurationService"
		};
		internal static Endpoint GetStoreOrderOptions = new()
		{
			MethodName = "GetStoreOrderOptions",
			ServiceName = "StoreService"
		};
		internal static Endpoint GetProductsByCategory = new()
		{
			MethodName = "GetProductsByCategory",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetProductUpSellsByProductId = new() 
		{
			MethodName = "GetProductUpSellsByProductId",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetProductByProductId = new()
		{
			MethodName = "GetProductByProductId",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetCategoryAndStartOrder = new()
		{
			MethodName = "GetCategoryandStartOrder",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetBasket = new()
		{
			MethodName = "GetBasket",
			ServiceName = "OrderService"

		};
		internal static Endpoint GetBasketAddProduct = new()
		{
			MethodName = "GetBasketAddProduct",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetBasketAddMultipleProducts = new()
		{
			MethodName = "GetBasketAddMultipleProducts",
			ServiceName = "OrderService"
		};
		internal static Endpoint GetPaymentOptions = new()
		{ 
			MethodName = "GetPaymentOptions",
			ServiceName = "PaymentService"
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
		internal static Endpoint StoreSearch = new()
		{
			MethodName = "StoreSearch",
			ServiceName = "StoreService"
		};
		internal static Endpoint StoreNameSearch = new()
		{
			MethodName = "GetStoreNames",
			ServiceName = "StoreService"
		};
	}
}
