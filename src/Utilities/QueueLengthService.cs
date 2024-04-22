using Azure.Storage.Queues;
using Common;
using Persistence;
using Persistence.Entities;

namespace Utilities
{
	public class QueueLengthService : IQueueLengthService
	{
		private readonly Repository _repository;
		public QueueLengthService(Repository repository)
		{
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
