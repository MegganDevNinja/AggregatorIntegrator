using System.Text;
using AggregatorIntegrator.Contracts;
using Azure.Storage.Blobs;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PnP.Framework.Modernization.Cache;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	public class MenuExporter : MenuBase
	{
		private readonly ILogger<MenuExporter> _logger;
		private readonly BlobContainerClient _blobServiceClient;


		public MenuExporter(ILogger<MenuExporter> logger, OHEICSService service, IOptions<Settings> options) : base(service)
		{
			_logger = logger;
			_blobServiceClient = new BlobContainerClient(options.Value.StorageConnectionString, "ExportMenus");
		}

		public async Task ExportMenuToStorage(string storeId, OrderAggregator orderAggregator) 
		{
			_logger.LogTrace($"Start Menu Export with storeId{storeId} and orderAggreator:{orderAggregator}");

			var menuItems = await MenuItems(storeId, orderAggregator);

			var sb = new StringBuilder();
			sb.AppendLine($"Product name," +
					$"PID," +
					$"SKU," +
					$"Title," +
					$"Description," +
					$"MarketingDescription," +
					$"DisplayOrder," +
					$"IsDefault," +
					$"IsMeal," +
					$"IsVisible," +
					$"Price," +
					$"Price," +
					$"Key Values");

			foreach(var group in menuItems.Value)
			{
				WriteGroup(sb, group);
			}
			var blobClient = _blobServiceClient.GetBlobClient($"Menu_{DateTime.Now.ToShortDateString}{DateTime.Now.ToShortTimeString()}.csv");

			await blobClient.UploadAsync(new BinaryData(sb.ToByteArray()));

			_logger.LogTrace($"Completed Export with storeId{storeId} and orderAggreator:{orderAggregator}");
		}

		private static void WriteGroup(StringBuilder stringBuilder, IGrouping<string, Product> items)
		{
			foreach (var item in items)
			{
				stringBuilder.AppendLine(
					$"{((IGrouping<string, Product>)item).Key}," +
					$"{item.ProductId}," +
					$"{item.ObjectNumber}," +
					$"{item.Title}," +
					$"{item.Description}," +
					$"{item.MarketingDescription}," +
					$"{item.DisplayOrder}," +
					$"{item.IsDefault}," +
					$"{item.IsMeal}," +
					$"{item.IsVisible}," +
					$"{item.Price}," +
					$"{item.Price}," +
					$"{ConvertKeyValues(item.ProductKeyValuePairList)}"
					);
			}
		}

		private static string ConvertKeyValues(PoS.OHEICS.Order.KeyValuePair[] keyValuePair)
		{ 
			if(keyValuePair == null )
			{
				return string.Empty;
			}
			List<string> keyvalues = new List<string>();

			foreach(var pair in keyValuePair)
			{
				keyvalues.Add($"{pair.key}:{pair.value}");
			}

			return string.Join(',', keyvalues);
		}
	}
}
