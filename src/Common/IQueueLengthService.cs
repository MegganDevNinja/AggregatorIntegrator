using System.Threading.Tasks;

namespace Common
{
	public interface IQueueLengthService
	{
		public Task<int> GetQueueLength(string connectionString, string queueName);
		public Task<int> GetMaxQueueLengthProperty();
	}
}
