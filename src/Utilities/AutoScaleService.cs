using Azure.ResourceManager;
using Common;
using Azure.ResourceManager.AppService;
using Azure.ResourceManager.Resources;

namespace Utilities
{
	public class AutoScaleService : IAutoScaleService
	{
		private readonly ArmClient _armClient;

		public AutoScaleService(ArmClient armClient)
		{
			_armClient = armClient;
		}

		public async Task<(bool, int)> ScaleUpAppServicePlan(AzureCredentials credentials)
		{
			var resourceGroup = await GetResourceGroupAsync(credentials);
			var appServicePlan = await GetAppServicePlanAsync(resourceGroup, credentials.AppServicePlanName);

			appServicePlan.Data.Sku.Capacity += 1;

			var result =
				await resourceGroup.GetAppServicePlans().CreateOrUpdateAsync(
				waitUntil: Azure.WaitUntil.Completed,
				name: credentials.AppServicePlanName,
				data: appServicePlan.Data
			);

			return (result.HasCompleted, (int)appServicePlan.Data.Sku.Capacity);
		}

		public async Task<bool> CanScaleAppServicePlanUp(AzureCredentials credentials)
		{
			var resourceGroup = await GetResourceGroupAsync(credentials);
			var appServicePlan = await GetAppServicePlanAsync(resourceGroup, credentials.AppServicePlanName);

			return appServicePlan.Data.Sku.Capacity < 2 ? true : false;
		}

		public async Task<bool> CanScaleAppServicePlanDown(AzureCredentials credentials)
		{
			var resourceGroup = await GetResourceGroupAsync(credentials);
			var appServicePlan = await GetAppServicePlanAsync(resourceGroup, credentials.AppServicePlanName);

			return appServicePlan.Data.Sku.Capacity > 1 ? true : false;
		}

		public async Task<(bool, int)> ScaleDownAppServicePlan(AzureCredentials credentials)
		{
			var resourceGroup = await GetResourceGroupAsync(credentials);
			var appServicePlan = await GetAppServicePlanAsync(resourceGroup, credentials.AppServicePlanName);


			appServicePlan.Data.Sku.Capacity -= 1;

			var result =
				await resourceGroup.GetAppServicePlans().CreateOrUpdateAsync(
				waitUntil: Azure.WaitUntil.Completed,
				name: credentials.AppServicePlanName,
				data: appServicePlan.Data
			);


			return (result.HasCompleted, (int)appServicePlan.Data.Sku.Capacity);

		}

		private async Task<ResourceGroupResource> GetResourceGroupAsync(AzureCredentials credentials)
		{
			var subscription = await _armClient.GetSubscriptions().GetAsync(credentials.SubscriptionId.ToString());
			return await subscription.Value.GetResourceGroupAsync(credentials.ResourceGroupName);
		}

		private async Task<AppServicePlanResource> GetAppServicePlanAsync(ResourceGroupResource resourceGroup, string appServicePlanName)
		{
			var appServicePlanIdentifier = AppServicePlanResource.CreateResourceIdentifier(resourceGroup.Id.SubscriptionId, resourceGroup.Data.Name, appServicePlanName);
			return (await _armClient.GetAppServicePlanResource(appServicePlanIdentifier).GetAsync()).Value;
		}


	}
}
