using System.Security.Cryptography.X509Certificates;
using AggregatorIntegrator.Contracts;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Azure.Storage.Blobs;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.SharePoint.Client;
using PnP.Framework;
using PoS;
using PoS.OHEICS.Order;

namespace Utilities
{
	public class SharepointImageUploader : MenuBase
	{
		private readonly Settings _settings;
		private readonly BlobContainerClient blobServiceClient;

		private readonly string clientId = "0496ee0a-81fb-4f22-8513-54b4974dd1fb";
		private readonly string siteurl = "https://whoppersa.sharepoint.com/sites/MarketingTracker";
		private readonly ILogger<SharepointImageUploader> _logger;
		private readonly MenuGenerationSettings _menuGenerationSettings;

		public SharepointImageUploader(ILogger<SharepointImageUploader> logger, OHEICSService service, TransactionService transactionService, IOptions<Settings> options, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, service, transactionService, menuGenerationSettings)
		{
			_settings = options.Value;
			blobServiceClient = new BlobContainerClient(_settings.StorageConnectionString, "images");
			_logger = logger;
			_menuGenerationSettings = menuGenerationSettings.Value;
		}

		public async Task GetMenuAndImagesAndSave(string storeId, OrderAggregator orderAggregator)
		{
			try
			{
				var menu = await _service.GetMenu(storeId,orderAggregator).ConfigureAwait(false);

				GetIds(menu.Value);

				await CopyImagesToStorage();

				_logger.LogInformation("Completed synch of sharepoint images");
			}
			catch (Exception ex)
			{
				_logger.LogError(ex.Message);
				throw;
			}
		}

		private async Task CopyImagesToStorage()
		{
			var auth = new AuthenticationManager(clientId, GetCertificate(), $"whoppersa.onmicrosoft.com");

			using ClientContext ctx = await auth.GetContextAsync(siteurl).ConfigureAwait(false);

			var currentWeb = ctx.Web;
			ctx.Load(currentWeb);
			ctx.Load(currentWeb.Lists);
			await ctx.ExecuteQueryRetryAsync().ConfigureAwait(false);

			var folders = currentWeb.Lists.GetByTitle("Documents").RootFolder.Folders;
			ctx.Load(folders);
			await ctx.ExecuteQueryRetryAsync().ConfigureAwait(false);

			foreach (var folder in folders)
			{
				ctx.Load(folder);
				if (folder.Name != "Delivery Aggregators") continue;
				ctx.Load(folder.Files);
				await ctx.ExecuteQueryRetryAsync().ConfigureAwait(false);

				var files = folder.FindFiles($"*");
				_logger.LogInformation($"Found {files.Count()} image files");
				foreach (var file in files)
				{
					var y = ids.FirstOrDefault(x => file.Name.Contains(x));
					if (y != null)
					{
						var crstream = file.OpenBinaryStream();
						ctx.Load(file);
						try
						{
							await ctx.ExecuteQueryRetryAsync().ConfigureAwait(false);
						}
						catch (Exception ex)
						{
							_logger.LogError(ex.Message);
							return;
						}

						var blobClient = blobServiceClient.GetBlobClient(y + ".jpg");

						if (crstream != null)
						{
							await blobClient.UploadAsync(crstream.Value, true).ConfigureAwait(false);
							imageIds.Add(y);
						}
						_logger.LogTrace("Uploading to Blob storage as blob:\n\t {0}\n", blobClient.Uri);
					}
				}
			}
		}

		private async Task WriteCategories(Category category, StreamWriter writer, int indent)
		{
			for (int i = 0; i < indent; i++)
			{
				writer.Write("\t");
			}
			writer.WriteLine($"Category: {category.Title}-{category.Categoryid}");
			foreach (var cat in category.Categories)
			{
				indent++;
				await WriteCategories(cat, writer, indent);
				foreach (var prod in cat.Products)
				{
					if (prod.IsVisible)
					{
						await WriteProduct(prod, writer, indent);
					}
				}
				indent--;
			}
		}

		private async Task WriteProduct(Product product, StreamWriter writer, int indent)
		{
			indent++;
			for (int i = 0; i < indent; i++)
			{
				writer.Write("\t");
			}
			var imageUri = imageIds.Contains(product.ProductId) ? blobServiceClient.GetBlobClient(product.ProductId + ".jpg").Uri.AbsoluteUri : "";
			var objNum = product.ProductKeyValuePairList.Where(x => x.key == "MenuItemNum" || x.key == "MenuObjectNumber").FirstOrDefault()?.value;
			await writer.WriteLineAsync($"Prod: {product.Title} - {objNum} - {product.ProductId} - {product.Price} - {imageUri}").ConfigureAwait(false);
			foreach (var rel in product.RelatedProducts)
			{
				await WriteRelatedProducts(rel, writer, indent, product.ProductId);
			}
		}

		private static X509Certificate2 GetCertificate()
		{
			var secretName = "SharepointCert";
			var keyVaultUri = new Uri($"https://kv-aggint-dev.vault.azure.net/");

			var client = new SecretClient(keyVaultUri, new DefaultAzureCredential());
			var secret = client.GetSecret(secretName);

			return new X509Certificate2(Convert.FromBase64String(secret.Value.Value));
		}
	}
}
