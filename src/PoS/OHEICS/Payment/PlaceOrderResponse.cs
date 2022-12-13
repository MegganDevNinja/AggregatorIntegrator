
namespace PoS.OHEICS.Payment
{
	internal class PlaceOrderResponse : ResponseBase<Order>
	{
	}
	public class Order
	{
		public bool IsSuccess { get; set; }
		public int OrderId { get; set; }
		public string OrderConfirmationNumber { get; set; }
	}
}
