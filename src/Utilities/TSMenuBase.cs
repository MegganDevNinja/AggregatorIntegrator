using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities
{
	public abstract class TSMenuBase
	{
		private readonly ITSMenuBuilder _tsMenuBuilder;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly ILogger<TSMenuBase> _logger;
		protected readonly TransactionService _transactionService;
		public string MenuName = $"Burger King Menu {DateTime.Now.ToShortDateString()} - {DateTime.Now.ToShortTimeString()}";
		private bool _noShakes;
		private bool _isHalaal;
		private bool _petBottle;
		public bool UnconventionalMeal;

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder) 
		{
			_logger = logger;
			_transactionService = transactionService;
			_tsMenuBuilder = menuBuilder;
			_menuGeneratorBuilder = menuGeneratorBuilder;
		}


		public async Task<Result<MenuResponse>> GetMenuAsync(string locRef, string rvcRef)
		{
			var tsMenu = await _tsMenuBuilder.GetMenuFromTS(locRef, rvcRef);

			if (tsMenu.IsFailure)
			{
				_logger.LogError(tsMenu.IsFailure 
					? $"Error getting menu from TS: {tsMenu.Error}"
					: $"Menu for store {locRef} is not valid and returned empty.");
				return Result.Failure<MenuResponse>(tsMenu.Error);
			}

			return tsMenu;
		}

		public TSMenu BuildMenuAsync(string locRef, string rvcRef)
		{
			_logger.LogInformation("Building TS menu. . .");

			var menu = _tsMenuBuilder
				.PopulateComboMeals(locRef, rvcRef, _isHalaal, _noShakes)
				.PopulateAlacarteItems(rvcRef, _isHalaal, _noShakes)
				.PopulateMenuSections(rvcRef, _noShakes)
				.Build();

			_logger.LogInformation("Building of menu complete. . .");
			return menu;
		}

		public bool IsHalaalMenu(string menuType)
		{
			_isHalaal = menuType.Contains(TSConstants.Halaal);
			return menuType.Contains("Halaal");
		}

		public bool IncludeShakes(string menuType)
		{
			_noShakes = menuType.Contains(Constants.ShakeBeverage);
			return menuType.Contains("Shakes");
		}

		public bool IsPetBottleStore(string menuType)
		{
			_petBottle = menuType.Contains("PET");
			return menuType.Contains("PET");
		}

		public string RemoveMealSuffix(string mealName) => mealName.Replace("Meal", "");

		public double GetMainItemPrice(ComboMeals? meal, Drinks? drink, ALaCarte? standardMeal, Meal promoMeal, bool promosActive)
		{
			return UnconventionalMeal
							? ComboMealMainItemPricing(meal.UnconventionalMeals)
							: drink is not null
							? drink.Prices.FirstOrDefault().PriceInRandsAndCents
							: meal.MediumMeal is not null && MainItemPricing(meal.MediumMeal) == 0 && !promosActive
							? standardMeal.Prices.FirstOrDefault().PriceInRandsAndCents
							: promosActive
							? MainItemPricing(promoMeal)
							: MainItemPricing(meal.MediumMeal ?? meal.ALaCarte);
		}

		public string GetMainItemSku(Drinks? drink, ComboGroups unconventionalMeal, ALaCarte? standardMeal, Meal promoMeal)
		{
			return UnconventionalMeal
							? unconventionalMeal.ComboMealId
							: drink is not null
							? drink.MenuItemId
							: promoMeal is not null
							? $"{promoMeal.ALaCarte?.MenuItemId} - {TSConstants.Promo}"
							: standardMeal?.MenuItemId ?? string.Empty;
		}

		public string GetMainItemImage(Drinks? drink, ComboGroups unconventionalMeal, ALaCarte? standardMeal, Meal promoMeal)
		{
			return UnconventionalMeal
							? unconventionalMeal.ImageUrl
							: drink is not null
							? drink.ImageUrl
							: promoMeal is not null
							? promoMeal.ALaCarte.ImageUrl
							: standardMeal?.ImageUrl ?? string.Empty;
		}

		public string GetMainItemDescription(Drinks? drink, ComboGroups unconventionalMeal, ALaCarte? standardMeal, Meal promoMeal)
		{
			return UnconventionalMeal
							? unconventionalMeal.Description
							: drink is not null
							? drink.Description
							: promoMeal is not null
							? promoMeal.ALaCarte.Description
							: standardMeal?.Description ?? string.Empty;
		}

		public ComboMealItems GetLowestDefaultItem(List<ComboMealItems> comboMealItems)
		{
			var lowestTag = comboMealItems?
						.SelectMany(item => item.Tags.Any() && item.Tags is not null ? item.Tags : Enumerable.Empty<string>())
						.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
						.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
						.FirstOrDefault() ?? string.Empty;

			return comboMealItems?.FirstOrDefault(item => item.Tags.Any(tag => tag.Contains(lowestTag))) ?? new ComboMealItems();
		}

		public double ComboMealMainItemPricing(List<ComboGroups> meal)
		{
			var defaultItems = meal?.Where(x => x.ComboMealItems.Any(item => item.IsDefault))
				.SelectMany(x => x.ComboMealItems.Where(item => item.IsDefault && !string.IsNullOrEmpty(item.MenuItemName)));

			var price = defaultItems?.Sum(item => item.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents);

			return price ?? 0;
		}

		public double MainItemPricing(Meal? meal)
		{

			var mainItem = meal?.ALaCarte is not null ? meal?.ALaCarte.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			var defaultSide = meal.Sides is not null && meal.Sides.Any() ? meal?.Sides.FirstOrDefault(side => side.IsDefault)?.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			var defaultDrink = meal.Drinks is not null && meal.Drinks.Any() ? meal?.Drinks.FirstOrDefault(drink => drink.IsDefault)?.Prices.FirstOrDefault()?.PriceInRandsAndCents : 0;
			double price = (double)mainItem + (double)defaultSide + (double)defaultDrink;

			return price;
		}

		public double GetMainItemPrice(List<ComboGroups> comboGroups, TSComboMeals comboMeal)
		{
			double price = 0;

			foreach (var group in comboMeal?.ComboGroups ?? new List<ComboGroups>())
			{
				if (group.IsMainGroup)
				{
					price += GetPrice(group?.ComboMealItems?.FirstOrDefault() ?? new ComboMealItems());

					if (comboMeal?.PromoType == TSConstants.Only)
						return price;
				}
				else
				{
					price = comboMeal switch
					{
						{ IsDipsAndSauces: true } => price + comboGroups?.LastOrDefault()?.Prices?.PriceInRandsAndCents ?? 0,
						{ IsShake: true } => price + comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Medium))?.Prices?.PriceInRandsAndCents ?? 0,
						_ => group.IsTshirt ? price : GetDefaultPrice(price, group, comboMeal)
					};
				}

				if (comboMeal.IsGroupedMeal || comboMeal.IsOutlierItem)
					return price;
			}
			return price;
		}

		private double GetDefaultPrice(double price, ComboGroups group, TSComboMeals comboMeal)
		{
			var comboMealItems = comboMeal.PromoType == TSConstants.LargeMeal
				? group.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList()
				: group.ComboMealItems;

			var defaultItem = GetLowestDefaultItem(comboMealItems ?? new List<ComboMealItems>());

			price += GetPrice(defaultItem);

			if (defaultItem.ComboPrices is null)
			{
				price += GetPrice(group?.ComboMealItems?.FirstOrDefault() ?? new ComboMealItems(), group);
			}
			return price;
		}

		private double GetPrice(ComboMealItems item = default!, ComboGroups comboGroup = default!)
		{
			return item?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ??
				comboGroup?.Prices?.PriceInRandsAndCents ?? 0;
		}

	}


}
