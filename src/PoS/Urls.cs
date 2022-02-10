namespace PoS
{
    internal static class Urls
    {
        internal static string StartSession = $"/SecurityServiceREST.svc/json/startsession";
        internal static string GetMenuAndStartOrder = $"/OrderServiceREST.svc/json/GetMenuAndStartOrder";
        internal static string GetCategoryAndStartOrder = $"/OrderServiceREST.svc/json/GetCategoryAndStartOrder";
        internal static string GetBasketAddProduct = $"/OrderServiceREST.svc/json/GetBasketAddProduct";
        internal static string CalculateTotal = $"/PaymentServiceREST.svc/json/CalculateTotal";
        internal static string PlaceOrder = $"/PaymentServiceREST.svc/json/PlaceOrder";
    }
}
