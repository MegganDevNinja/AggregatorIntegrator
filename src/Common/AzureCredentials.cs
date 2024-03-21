using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common
{
	public class AzureCredentials
	{
		public string SubscriptionId { get; set; } = default!;
		public string ResourceGroupName { get; set; } = default!;
		public string AppServicePlanName { get; set; } = default!;
	}
}
