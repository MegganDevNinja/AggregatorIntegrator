namespace PoS
{
    internal static class Urls
    {
        internal static string StartSession = $"/UIServices/SecurityServiceREST.svc/json/startsession";
        internal static string GetMenuAndStartOrder = $"/UIServices/OrderServiceREST.svc/json/GetMenuAndStartOrder";
        internal static string GetCategoryAndStartOrder = $"/UIServices/OrderServiceREST.svc/json/GetCategoryAndStartOrder";
        internal static string GetBasketAddProduct = $"/UIServices/OrderServiceREST.svc/json/GetBasketAddProduct";
        internal static string CalculateTotal = $"/UIServices/PaymentServiceREST.svc/json/CalculateTotal";
        internal static string PlaceOrder = $"/UIServices/PaymentServiceREST.svc/json/PlaceOrder";
    }
}
