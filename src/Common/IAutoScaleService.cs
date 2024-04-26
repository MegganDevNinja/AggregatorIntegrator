using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Common
{
	public interface IAutoScaleService
	{
		Task<(bool, int)> ScaleUpAppServicePlan(AzureCredentials credentials);
		Task<bool> CanScaleAppServicePlanDown(AzureCredentials credentials);
		Task<bool> CanScaleAppServicePlanUp(AzureCredentials credentials);
		Task<(bool, int)> ScaleDownAppServicePlan(AzureCredentials credentials);
	}
}
