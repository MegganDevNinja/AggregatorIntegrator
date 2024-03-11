using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Azure.Storage.Queues;
using Common;
using Microsoft.Extensions.Logging;
using Persistence;
using Persistence.Entities;

namespace Utilities
{
	public class QueueLengthService : IQueueLengthService
	{
		private readonly ILogger<QueueLengthService> _logger;
		private readonly Repository _repository;
		public QueueLengthService(Logger<QueueLengthService> logger, Repository repository)
		{
			_logger = logger;
			_repository= repository;
		}
		public async Task<int> GetQueueLength(string connectionString, string queueName)
		{
			var queueClient = new QueueClient(connectionString, queueName);

			var queueProperties = await queueClient.GetPropertiesAsync();
			var queuelength = queueProperties?.Value.ApproximateMessagesCount ?? 0;
			return queuelength;
		}

		public async Task<int> GetMaxQueueLengthProperty()
		{
			var result = await _repository.Get<AutoScalingProperties>();

			return result.Value.FirstOrDefault()?.AutoScaleAtQueueLength ?? 0;
		}

		 
	}
}
