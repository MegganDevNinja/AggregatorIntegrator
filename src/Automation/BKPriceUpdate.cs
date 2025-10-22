using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Automation.Models;
using Automation.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Utilities.Interfaces;
using Utilities.MenuGenerators.UberEats;

namespace Automation
{
	public class BKPriceUpdate
	{
		private readonly ILogger<BKPriceUpdate> _logger;
		private readonly IPriceUpdateService _priceUpdateService;
		private readonly TransactionServicesMenuGenerator _uberMenuGenerator;
		private readonly ITSMenuBuilder _tsMenuBuilder;

		public BKPriceUpdate(ILogger<BKPriceUpdate> logger, IPriceUpdateService priceUpdateService, TransactionServicesMenuGenerator uberMenuGenerator, ITSMenuBuilder tsMenuBuilder)
		{
			_logger = logger;
			_priceUpdateService = priceUpdateService;
			_uberMenuGenerator = uberMenuGenerator;
			_tsMenuBuilder = tsMenuBuilder;
		}

		[Function("BKPriceUpdate")]
		public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequest req)
		{
			await _priceUpdateService.TriggerLogicAppAsync();
			return new StatusCodeResult(StatusCodes.Status200OK);
		}

		[Function("ImportMenuPriceData")]
		public async Task<IActionResult> ImportMenuPriceData([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
		{
			var body = await new StreamReader(req.Body).ReadToEndAsync();
			if (string.IsNullOrWhiteSpace(body))
				return new BadRequestObjectResult("No content received.");

			var lines = body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
			if (lines.Length < 2)
				return new BadRequestObjectResult("CSV must have a header and at least one row.");

			var headers = lines[0].Split(',');

			var data = lines
				.Skip(1)
				.Select(line => line.Split(','))
				.Where(fields => fields.Length == headers.Length)
				.Select(fields => headers
					.Select((header, index) => new { header, value = fields[index] })
					.ToDictionary(pair => pair.header, pair => (object)pair.value))
				.ToList();

			var json = JsonConvert.SerializeObject(data);
			var mappedMenuData = JsonConvert.DeserializeObject<List<PriceUpdateDTO>>(json);

			var tsMenu = await _uberMenuGenerator.GetFormattedTSMenuForStoreAsync("101015", "Classic");


			foreach (var row in mappedMenuData ?? new List<PriceUpdateDTO>())
			{

				var alaCarteItem = tsMenu?.ComboMeals.FirstOrDefault(item => item.ALaCarte.ALaCarte is not null && item.ALaCarte.ALaCarte.MenuItemId == row.Sku)
					?? null;

				if (alaCarteItem is not null)
				{
					var alaCarteItemPrice = alaCarteItem.ALaCarte.ALaCarte.Prices?.FirstOrDefault()?.Price ?? 0;

					if (alaCarteItemPrice != row.FormattedPrice)
					{
						_logger.LogInformation($"A la carte item: {row.MealName} ({row.Sku}) has incorrect price. Expected: {row.FormattedPrice}, but got {alaCarteItemPrice}");
					}

				}

				var comboMeal = tsMenu?.ComboMeals.FirstOrDefault(meal => meal.MediumMeal is not null && meal.MediumMeal.Id == row.Sku)?.MediumMeal
					?? null;

				if (comboMeal is not null)
				{
					var mainItemPrice = comboMeal.ALaCarte.Prices?.FirstOrDefault()?.Price;
					var defaultSide = comboMeal.Sides.FirstOrDefault(side => side.IsDefault)?.Prices?.FirstOrDefault()?.Price ?? 0;
					var defaultDrink = comboMeal.Drinks.FirstOrDefault(drink => drink.IsDefault)?.Prices?.FirstOrDefault()?.Price ?? 0;
					var comboPrice = mainItemPrice + defaultSide + defaultDrink;

					if (row.Group == "2 for Combo")
						comboPrice = comboPrice * 2;

					if (comboPrice != row.FormattedPrice)
					{
						_logger.LogInformation($"Combo Meal: {row.MealName} ({row.Sku}) has incorrect price. Expected: {row.FormattedPrice}, but got {comboPrice}");
					}
				}

				var unconventionalMeal = tsMenu?.ComboMeals.SelectMany(meal => meal.UnconventionalMeals).Where(group => group.ComboMealId == row.Sku);

				if (unconventionalMeal is null || !unconventionalMeal.Any())
					continue;

				var unconventionalMealDefaultItems = unconventionalMeal.SelectMany(item => item.ComboMealItems).Where(item => item.IsDefault).ToList();
				var unconventionalMealPrice = unconventionalMealDefaultItems.Sum(price => price.ComboPrices?.FirstOrDefault()?.Price ?? 0);

				if (unconventionalMealPrice != row.FormattedPrice)
				{
					_logger.LogInformation($"Unconventional Meal: {row.MealName} ({row.Sku}) has incorrect price. Expected: {row.FormattedPrice}, but got {unconventionalMealPrice}");
				}

			}

			_logger.LogInformation("Price update check complete...");

			return new OkObjectResult(data);
		}
	}
}
