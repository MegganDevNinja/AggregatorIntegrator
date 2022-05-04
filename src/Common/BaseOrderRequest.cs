namespace Common
{
	public abstract class BaseOrderRequest
	{
		public abstract string Aggregator { get; }
		public string OrderId { get; set; } = default!;
	}
}
