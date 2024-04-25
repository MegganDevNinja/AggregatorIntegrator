using Microsoft.Extensions.Hosting;
using Persistence;
using PoS;
using System.Threading.Tasks;
using System.Threading;
using System;
using TransactionServices;
using Common;
using Microsoft.Extensions.Logging;

public class TTLService : BackgroundService
{
	private readonly ICacheService _cacheService;
	private readonly TransactionService _transactionService;
	private readonly ILogger<TTLService> _logger;	

	public TTLService(ICacheService cacheService, TransactionService transactionService, ILogger<TTLService> logger)
	{
		_cacheService = cacheService;
		_transactionService = transactionService;
		_logger = logger;
	}

	protected override Task ExecuteAsync(CancellationToken cancellationToken)
	{
		_logger.LogInformation("TTLService: Service has started");
		var timer = new Timer(async _ => 
		{ 
			await ValidateTTL(null); 
		}, 
		null,
		TimeSpan.Zero,
		TimeSpan.FromMinutes(5));

		return Task.CompletedTask;
	}

	private async Task ValidateTTL(object? state)
	{
		_logger.LogInformation("TTLService: Validating token ttl.");
		var timeTillExpiration = _cacheService.GetTTL();

		if (timeTillExpiration < TimeSpan.FromDays(1))
		{
			await _transactionService.Authorize();
			var authorizationCode = await _transactionService.SignIn();
			await _transactionService.GetAccessTokenAuth(authorizationCode);
			_logger.LogInformation("TTLService: Token has been refreshed.");
		}
	}

	private TimeSpan DelayUntilNextRun()
	{
		var currentTime = DateTime.Now;
		var nextRunTime = new DateTime(currentTime.Year, currentTime.Month, currentTime.Day, 0, 15, 0);

		nextRunTime = currentTime > nextRunTime ? nextRunTime.AddDays(1) : nextRunTime;

		return nextRunTime - currentTime;
	}
}
