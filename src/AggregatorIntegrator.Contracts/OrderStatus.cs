namespace AggregatorIntegrator.Contracts
{
	public enum OrderStatus
	{
		/// <summary>
		/// Received at the API
		/// </summary>
		Received,
		/// <summary>
		/// Stored to repository
		/// </summary>
		Retrieved,
		/// <summary>
		/// Could not retrieve order data from aggregator
		/// </summary>
		NotRetrieved,
		/// <summary>
		/// Submitted to the POS system
		/// </summary>
		SentToPoS,
		/// <summary>
		/// Failed to submit to the POS system
		/// </summary>
		FailedSentToPoS,
		/// <summary>
		/// Declined with aggregator
		/// </summary>
		Declined,
		/// <summary>
		/// Decline failed with Aggregator
		/// </summary>
		DeclineFailed,
		/// <summary>
		/// Confirmed with aggregator
		/// </summary>
		Confirmed,
		/// <summary>
		/// Could not confirm with Aggregator
		/// </summary>
		ConfirmationFailed,
		/// <summary>
		/// Order completed
		/// </summary>
		Complete,
		/// <summary>
		/// Order triggered timeout, to be cancelled
		/// </summary>
		TimedOut,
		/// <summary>
		/// Unexpected Critical failure 
		/// </summary>
		Failure,
		/// <summary>
		/// Preparing an Order
		/// </summary>
		PreparingOrder,
		/// <summary>
		/// Placing an Order
		/// </summary>
		PlacingOrder
	}
}
