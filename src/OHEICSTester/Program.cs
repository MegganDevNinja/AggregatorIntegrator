
using Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PoS;
using PoS.Contracts;

var configuration = new ConfigurationBuilder()
			.SetBasePath(Directory.GetCurrentDirectory())
			.AddJsonFile("appsettings.json", optional: false)
			.AddEnvironmentVariables()
			.Build();

var builder = new HostBuilder()
			   .ConfigureServices((hostContext, services) =>
			   {
				   services.AddHttpClient(Constants.OHEICSClient, config =>
				   {
					   config.BaseAddress = new Uri("https://bksa-oheics-sws.oracleindustry.com");
				   });
				   services.Configure<Settings>(configuration.GetSection("Settings"));
				   services.AddTransient<OHEICSService>();
			   }).UseConsoleLifetime();

var host = builder.Build();

using (var serviceScope = host.Services.CreateScope())
{
	var services = serviceScope.ServiceProvider;

	try
	{
		var myService = services.GetRequiredService<OHEICSService>();
		var modifiers = new List<Order.Item>();
		modifiers.Add(new Order.Item
		{
			Quantity = 1,
			ProductId = 27221,
			Modifiers = new List<Order.Item>
			{
				new Order.Item
				{
					Quantity = 1,
					ProductId = 27355,
					ParentProductId = 27221
				}
			}
		});
		var result = await myService.CreateOrder(new PoS.Contracts.Order()
		{
			AggregatorOrderId = "123",
			StoreId = "1344",
			Items = Enumerable.Range(1, 4).Select(x => new Order.Item()
			{
				Quantity = x,
				ProductId = 26387,
				Modifiers = modifiers
			}).ToList()
		}).ConfigureAwait(false);

		Console.WriteLine(result.IsFailure);
	}
	catch (Exception ex)
	{
		Console.WriteLine("Error Occured");
	}
}


