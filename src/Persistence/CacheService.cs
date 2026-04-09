using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AggregatorIntegrator.Contracts;
using Common;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using static Common.ICacheService;

namespace Persistence
{
	public class CacheService : ICacheService
	{
		private readonly IMemoryCache _memoryCache;
		public CacheService(IMemoryCache memoryCache)
		{
			_memoryCache = memoryCache ?? throw new ArgumentNullException(nameof(memoryCache));
		}

		public CachedToken? Get()
		{
			try
			{
				_memoryCache.TryGetValue("id_token", out string? idToken);
				_memoryCache.TryGetValue("expiry_date", out DateTime expiryDate);

				return new CachedToken
				{
					IdToken = idToken ?? string.Empty,
					ExpiryDate = expiryDate
				};
			}
			catch 
			{
				return null;
			}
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

		public void Set(string idToken, string refreshToken, DateTime expiryDate)
		{
			_memoryCache.Set("refresh_token", refreshToken);
			_memoryCache.Set("id_token", idToken);
			_memoryCache.Set("expiry_date", expiryDate);
		}

		public TimeSpan? GetTokenExpiryTime()
		{
			 _memoryCache.TryGetValue("AbsoluteExpirationRelativeToNow", out TimeSpan? AbsoluteExpirationRelativeToNow);
			
			return AbsoluteExpirationRelativeToNow;
		}
	}
}
