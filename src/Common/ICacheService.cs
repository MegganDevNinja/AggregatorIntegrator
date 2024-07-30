using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;

namespace Common
{
	public interface ICacheService
	{
		string? Get();
		string? GetRefreshToken();
		string? Get(OrderAggregator aggregator);
		void Set(OrderAggregator aggregator, string token);
		void Set(string accessToken, string refreshToken);
		TimeSpan? GetTokenExpiryTime();
	}
}
