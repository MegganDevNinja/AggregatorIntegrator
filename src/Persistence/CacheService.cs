using System;
using System.Collections.Generic;
using AggregatorIntegrator.Contracts;
using Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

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
			if (_memoryCache.TryGetValue("id_token", out string accessToken))
			{
				return accessToken;
			}
			return null;
		}

		public string? GetRefreshToken()
		{
			if(_memoryCache.TryGetValue("refresh_token", out string refreshToken))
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
			_memoryCache.Set("AbsoluteExpirationRelativeToNow", cacheEntryOptions.AbsoluteExpirationRelativeToNow);
		}

		public void Set(string accessToken, string refreshToken)
		{
			var cacheEntryOptions = new MemoryCacheEntryOptions
			{
				AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(14),
			};

			_memoryCache.Set("refresh_token", refreshToken, cacheEntryOptions);
			_memoryCache.Set("id_token", accessToken, cacheEntryOptions);
			_memoryCache.Set("AbsoluteExpirationRelativeToNow", cacheEntryOptions.AbsoluteExpirationRelativeToNow);
		}

		public TimeSpan? GetTokenExpiryTime()
		{
			 _memoryCache.TryGetValue("AbsoluteExpirationRelativeToNow", out TimeSpan? AbsoluteExpirationRelativeToNow);
			
			return AbsoluteExpirationRelativeToNow;
		}
	}
}
