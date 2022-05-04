using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;

namespace Monitoring
{
	public static class LogExtensions
	{
		public static async Task<Result<T>> Log<T>(this Task<Result<T>> resultTask, ILogger logger, string? info = null, [CallerMemberName] string? method = null)
		{
			Result<T> result = await resultTask;

			logger.LogInformation(method);

			if (info is not null)
				logger.LogInformation(info);

			if (result.IsFailure)
				logger.LogError(result.Error);

			return result;
		}
	}
}
