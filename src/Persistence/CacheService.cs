using System;
using AggregatorIntegrator.Contracts;
using Common;
using Microsoft.Extensions.Caching.Memory;

namespace Persistence
{
	public class CacheService : ICacheService
	{
		private readonly IMemoryCache _memoryCache;
		public CacheService(IMemoryCache memoryCache)
		{
			_memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
		}

		public string? Get()
		{
			if (_memoryCache.TryGetValue("refresh_token", out string refreshToken))
			{
				return refreshToken;
			}
			return null;
		}

		public string? Get(OrderAggregator aggregator)
		{
			if(_memoryCache.TryGetValue(aggregator, out string token))
			{
				return token;
			}
			return null;
		}

		public void Set(OrderAggregator aggregator,string token)
		{
			var cacheEntryOptions = new MemoryCacheEntryOptions
			{
				AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(20),
			};

			_memoryCache.Set(aggregator, token, cacheEntryOptions);
		}

		public void Set(string refreshToken)
		{
			var cacheEntryOptions = new MemoryCacheEntryOptions
			{
				AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(14),
			};

			_memoryCache.Set("refresh_token", refreshToken, cacheEntryOptions);
		}
	}
}
