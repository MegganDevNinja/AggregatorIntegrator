namespace AggregatorIntegrator.Contracts
{
    public enum OrderStatus
	{
		/// <summary>
		/// Another order received with same order Id, ie. idempotency failed
		/// </summary>
		DuplicateReceived,
		/// <summary>
		/// Received at the API
		/// </summary>
		Received,
		/// <summary>
		/// Transforming of incoming request to internal type failed
		/// </summary>
		TransformFailed,
		/// <summary>
		/// Stored to repository
		/// </summary>
		Ingested,
		/// <summary>
		/// Retrieved order from partner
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
		Complete		
	}
}
