using System;
using AggregatorIntegrator.Contracts;

namespace Common
{
	public interface ICacheService
	{
		CachedToken? Get();
		string? GetRefreshToken();
		string? Get(OrderAggregator aggregator);
		void Set(OrderAggregator aggregator, string token);
		void Set(string accessToken, string refreshToken, DateTime expiryDate);
		TimeSpan? GetTokenExpiryTime();

		public record CachedToken
		{
			public string AccessToken { get; init; } = default!;
			public DateTime ExpiryDate { get; init; } = default!;
		}
	}
}
