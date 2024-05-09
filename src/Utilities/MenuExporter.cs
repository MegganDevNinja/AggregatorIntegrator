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
using CSharpFunctionalExtensions;

namespace Utilities
{
	public class MenuExporter : MenuBase
	{
		private readonly ILogger<MenuExporter> _logger;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly BlobContainerClient _blobServiceClient;
		private const int maxColumns = 18;

		public MenuExporter(ILogger<MenuExporter> logger, OHEICSService service, TransactionService transactionService, IOptions<Settings> options, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service, transactionService, menuGenerationSettings)
		{
			_logger = logger;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_blobServiceClient = new BlobContainerClient(options.Value.StorageConnectionString, "exportmenus");
		}

		public async Task ExportAllConfiguredMenus(OrderAggregator orderAggregator)
		{
			var exportMenu = orderAggregator switch
			{
				OrderAggregator.MrD => _menuGenerationSettings.MrD.MenuDetail
					.Select(async m => await ExportMenuToStorage(m.StoreId, OrderAggregator.MrD, (product) =>
					{
						if (m.Exlusions.Any())
						{
							return !m.Exlusions.Any(x => product.Title.Contains(x, StringComparison.InvariantCultureIgnoreCase));
						}
						return true;
					})),
				_ => throw new NotImplementedException()
			};

			await Task.WhenAll(exportMenu);
		}


		public async Task ExportMenuToStorage(string storeId, OrderAggregator orderAggregator, Func<Product,bool> exlusions)
		{
			_logger.LogTrace($"Start Menu Export with storeId{storeId} and orderAggreator:{orderAggregator}");

			var menuItems = await MenuItems(storeId, orderAggregator, exlusions);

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

			var blobClient = _blobServiceClient.GetBlobClient($"{storeId}-{DateTime.Now.ToString("dd_MM_yyyy_HH_mm_ss", CultureInfo.InvariantCulture)}_{new Random().Next()}.csv");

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
			stringBuilder.AppendLine($"{string.Join(',', Enumerable.Range(1, level).Select(x => "\"\""))}" +
				$",\"{relatedProduct.Title}\"," +
				$"{postFix}" +
				$",{GetAttributeValues(relatedProduct)}");

			if (relatedProduct.RelatedProducts is not null && relatedProduct.RelatedProducts.Any())
			{
				var currentLevel = level + 1;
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
