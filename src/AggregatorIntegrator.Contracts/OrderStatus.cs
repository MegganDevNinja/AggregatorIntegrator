namespace AggregatorIntegrator.Contracts
{
    public enum OrderStatus
    {
		/// <summary>
		/// Received at the API and stored
		/// </summary>
        Received,
		/// <summary>
		/// Submitted to the POS system
		/// </summary>
        SentToPoS,
		/// <summary>
		/// Failed to submit to the POS system
		/// </summary>
        FailedSentToPoS
    }
}
