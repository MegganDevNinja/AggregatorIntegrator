using System.Globalization;
using System.Text;
using AggregatorIntegrator.Contracts;
using Azure.Storage.Blobs;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PoS;
using PoS.OHEICS.Order;
using Product = PoS.OHEICS.Order.Product;

namespace Utilities
{
	public class MenuExporter : MenuBase
	{
		private readonly ILogger<MenuExporter> _logger;
		private readonly BlobContainerClient _blobServiceClient;
		private const int maxColumns = 18;

		public MenuExporter(ILogger<MenuExporter> logger, OHEICSService service, IOptions<Settings> options) : base(logger, service)
		{
			_logger = logger;
			_blobServiceClient = new BlobContainerClient(options.Value.StorageConnectionString, "exportmenus");
		}

		public async Task ExportMenuToStorage(string storeId, OrderAggregator orderAggregator)
		{
			_logger.LogTrace($"Start Menu Export with storeId{storeId} and orderAggreator:{orderAggregator}");

			var menuItems = await MenuItems(storeId, orderAggregator);

			var sb = new StringBuilder();
			sb.AppendLine($"Converted Menu name," +
				$"{string.Join(',', Enumerable.Range(1, 7).Select(x => "\"\""))} " +
				$"\"PID\"," +
				$"\"SKU\"," +
				$"\"CategoryId\"," +
				$"\"Title\"," +
				$"\"Price\"," +
				$"\"Description \"," +
				$"\"MarketingDescription\"," +
				$"\"DisplayOrder \"," +
				$"\"IsDefault \"," +
				$"\"IsSalebale \"," +
				$"\"IsVisible\"");

			foreach (var group in menuItems.Value)
			{
				sb.AppendLine($"{group.Key},{string.Join(',', Enumerable.Range(2, maxColumns).Select(x => "\"\""))}");
				WriteGroup(sb, group);
			}

			await _blobServiceClient.CreateIfNotExistsAsync().ConfigureAwait(false);

			var blobClient = _blobServiceClient.GetBlobClient($"{DateTime.Now.ToString("dd_MM_yyyy_HH_mm",CultureInfo.InvariantCulture)}.csv");

			await blobClient.UploadAsync(BinaryData.FromBytes(Encoding.GetEncoding("ISO-8859-1").GetBytes(sb.ToString())));

			_logger.LogTrace($"Completed Export with storeId{storeId} and orderAggreator:{orderAggregator}");
		}

		private static void WriteGroup(StringBuilder stringBuilder, IGrouping<string, Product> items)
		{
			foreach (var item in items)
			{
				stringBuilder.AppendLine($",\"{item.Title}\",{string.Join(',', Enumerable.Range(1, 5).Select(x => "\"\""))},{GetAttributeValues(item)}");
				if (item.RelatedProducts is not null && item.RelatedProducts.Any()) 
				{
					foreach (var relatedProduct in item.RelatedProducts)
					{
						WriteRelatedProducts(stringBuilder, relatedProduct, 1);
					}
				}
			};
		}

		private static void WriteRelatedProducts(StringBuilder stringBuilder, RelatedProduct relatedProduct, int level)
		{
			string postFix = string.Empty;

			if (level < 6)
			{
				postFix = $"{string.Join(',', Enumerable.Range(1, 6 - level).Select(x => "\"\""))}";
			}
			stringBuilder.AppendLine($"{ string.Join(',', Enumerable.Range(1, level).Select(x => "\"\""))}" +
				$",\"{relatedProduct.Title}\"," +
				$"{postFix}" +
				$",{GetAttributeValues(relatedProduct)}");

			if (relatedProduct.RelatedProducts is not null && relatedProduct.RelatedProducts.Any())
			{
				var currentLevel = level+1;
				foreach (var relatedproduct in relatedProduct.RelatedProducts)
				{ 
					WriteRelatedProducts(stringBuilder, relatedproduct, currentLevel);
				}
			}
		}

		private static string GetAttributeValues(RelatedProduct product)
		{
			return $"\"{product.ProductId}\"," +
				$"\"{product.ObjectNumber}\"," +
				$"\"{product.ParentCategory.Categoryid}\"," +
				$"\"{product.Title}\"," +
				$"\"{product.Price}\"," +
				$"\"{product.Description.Trim()} \"," +
				$"\"{product.MarketingDescription} \"," +
				$"\"{product.DisplayOrder} \"," +
				$"\"{product.IsDefault} \"," +
				$"\"{product.IsSaleable} \"," +
				$"\"{product.IsVisible}\"," +
				$"{ConvertKeyValues(product.ProductKeyValuePairList)}";
		}

		private static string GetAttributeValues(Product product)
		{
			return $"\"{product.ProductId}\"," +
				$"\"{product.ObjectNumber}\"," +
				$"\"{product.ParentCategory.Categoryid}\"," +
				$"\"{product.Title}\"," +
				$"\"{product.Price}\"," +
				$"\"{product.Description.Trim()} \"," +
				$"\"{product.MarketingDescription} \"," +
				$"\"{product.DisplayOrder} \"," +
				$"\"{product.IsDefault} \"," +
				$"\"\"," +
				$"\"{product.IsVisible}\"," +
				$"{ConvertKeyValues(product.ProductKeyValuePairList)}";
		}

		private static string ConvertKeyValues(PoS.OHEICS.Order.KeyValuePair[] keyValuePair)
		{
			if (keyValuePair == null)
			{
				return string.Empty;
			}
			List<string> keyvalues = new List<string>();

			foreach (var pair in keyValuePair)
			{
				keyvalues.Add($"\"{pair.key}:{pair.value}\"");
			}

			return string.Join(',', keyvalues);
		}
	}
}
