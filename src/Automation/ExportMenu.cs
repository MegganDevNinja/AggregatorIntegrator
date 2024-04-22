using System;
using System.Threading.Tasks;
using AggregatorIntegrator.Contracts;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Utilities;

namespace Automation
{
	public class ExportMenu
	{
		private readonly ILogger<ExportMenu> _logger;
		private readonly MenuExporter _menuExporter;

		private const string AggregatorKey = "AggregatorId";
		private const string StoreIdKey = "";

		public ExportMenu(ILogger<ExportMenu> logger, MenuExporter menuExporter)
		{
			_logger = logger;
			_menuExporter = menuExporter;
		}

		[Function("ExportMenu")]
		public async Task<IActionResult> Run(
			[HttpTrigger(AuthorizationLevel.Function, "get", "post", Route = null)] HttpRequest req,
			ILogger log)
		{
			_logger.LogInformation("Export menu started");

			if (!req.Query.ContainsKey(AggregatorKey))
			{
				return new BadRequestObjectResult($"Requires parameter {AggregatorKey}, optional {StoreIdKey}");
			}

			if (req.Query.ContainsKey(StoreIdKey))
			{
				await _menuExporter.ExportMenuToStorage(GetStoreId(req),GetAggregator(req),p => true);
				return new OkResult();
			}
			
			await _menuExporter.ExportAllConfiguredMenus(GetAggregator(req));

			return new OkResult();
		}

		private string GetStoreId(HttpRequest request)
			=> request.Query[StoreIdKey];

		private OrderAggregator GetAggregator(HttpRequest request)
			=> (OrderAggregator)Enum.Parse(typeof(OrderAggregator), request.Query[AggregatorKey]);
	}
}
