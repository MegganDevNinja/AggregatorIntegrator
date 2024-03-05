using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.Storage.Queues;
using Common;
using Microsoft.Extensions.Logging;

namespace Utilities
{
	public class QueueLengthService : IQueueLengthService
	{
		private readonly ILogger<QueueLengthService> _logger;
		public QueueLengthService(Logger<QueueLengthService> logger)
		{
			_logger = logger;
		}
		public async Task<int> GetQueueLength(string connectionString, string queueName)
		{
			var queueClient = new QueueClient(connectionString, queueName);

			var queueProperties = await queueClient.GetPropertiesAsync();
			var queuelength = queueProperties?.Value.ApproximateMessagesCount ?? 0;
			return queuelength;
		}

		 
	}
}
