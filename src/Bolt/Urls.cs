namespace Bolt
{
    internal static class Urls
    {
        internal static string PushMenu = "/delivery-provider-pos/genericClient/pushMenu";
        internal static string UpdateMenuAvailability = "/delivery-provider-pos/genericClient/updateMenuItemAvailability";
        internal static string AcceptOrder = "/delivery-provider-pos/genericClient/acceptOrder";
        internal static string RejectOrder = "/delivery-provider-pos/genericClient/rejectOrder";
        internal static string OrderReadyForPickup = "/delivery-provider-pos/genericClient/markOrderAsReadyForPickUp";
        internal static string OrderPickedUp = "/delivery-provider-pos/genericClient/markOrderAsPickedUp";
        internal static string StartAcceptingOrders = "/delivery-provider-pos/genericClient/startAcceptingOrders";
        internal static string PauseOrders = "/delivery-provider-pos/genericClient/pauseOrders";
        internal static string UpdateProviderSchedule = "/delivery-provider-pos/genericClient/updateProviderSchedule";
    }
}
