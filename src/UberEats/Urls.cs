namespace UberEats
{
    internal static class Urls
    {
        internal const string Auth = "/oauth/v2/token";
        internal const string Order = "/v2/eats/order/";
        internal const string Orders = "/v1/eats/orders/";
        internal const string OrderAccept = "/accept_pos_order";
        internal const string OrderDeny = "/deny_pos_order";
        internal const string OrderCancel = "/cancel";
		internal const string Stores = "/v1/eats/stores?limit=300";
    }
}
