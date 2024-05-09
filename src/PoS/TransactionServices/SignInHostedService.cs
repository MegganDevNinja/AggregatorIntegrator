using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using PoS;

namespace TransactionServices
{
	public class SignInHostedService : IHostedService
	{
		private readonly TransactionService _transactionService;

		public SignInHostedService(TransactionService transactionService)
		{
			_transactionService = transactionService;
		}

		public async Task StartAsync(CancellationToken cancellationToken)
		{
			await _transactionService.Authorize();
			var authorizationCode = await _transactionService.SignIn();
			await _transactionService.GetAccessTokenAuth(authorizationCode);
		}

		public Task StopAsync(CancellationToken cancellationToken)
		{
			return Task.CompletedTask;
		}
	}
}
