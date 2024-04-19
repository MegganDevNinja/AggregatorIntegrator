using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Hosting;
using Microsoft.VisualBasic;
using Persistence;
using PoS;



namespace PoS.TransactionServices
{
	public class TTLService : IHostedService
	{
		private readonly CacheService _cacheService;
		private Timer _timer;
		private readonly IMemoryCache _memoryCache;
		private readonly TransactionService _transactionService;

		public TTLService(CacheService cacheService, Timer? timer, TransactionService? transactionService)
		{
			_cacheService = cacheService;
			_timer = timer;
			_transactionService = transactionService;
		}

		public Task StartAsync(CancellationToken cancellationToken)
		{
			var delay = delayUntilNextRun();

			_timer = new Timer(validateTTL, null, TimeSpan.Zero, TimeSpan.FromMinutes(1));

			return Task.CompletedTask;
		}

		private async void validateTTL(object? state)
		{
			var timeTillExpiration = _cacheService.GetTTL();

			if (timeTillExpiration < TimeSpan.FromDays(1))
			{
				await _transactionService.GetAccessToken();
			}
		}

		public Task StopAsync(CancellationToken cancellationToken)
		{
			_timer?.Change(Timeout.Infinite, 0);
			return Task.CompletedTask;
		}

		private TimeSpan delayUntilNextRun()
		{
			var now = DateTime.Now;
			var nextRun = new DateTime(now.Year, now.Month, now.Day, 0, 15, 0);
			if (now > nextRun)
			{
				nextRun = nextRun.AddDays(1);
			}
			return nextRun - now;
		}
	}
}
