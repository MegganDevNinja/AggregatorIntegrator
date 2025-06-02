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
		public bool UnconventionalMeal;

		public TSMenuBase(ILogger<TSMenuBase> logger, TransactionService transactionService, ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder) 
		{
			_logger = logger;
			_transactionService = transactionService;
			_tsMenuBuilder = menuBuilder;
			_menuGeneratorBuilder = menuGeneratorBuilder;
		}


		public async Task<Result<ITSMenuBuilder>> GetMenuAsync(string locRef, string rvcRef)
		{
			var tsMenu = await _tsMenuBuilder.GetMenuFromTS(locRef, rvcRef);

			if (!tsMenu.Value.IsMenuResponseValid() || tsMenu.IsFailure)
			{
				_logger.LogError(tsMenu.IsFailure 
					? $"Error getting menu from TS: {tsMenu.Error}"
					: $"Menu for store {locRef} is not valid and returned empty.");
				return null;
			}

			return tsMenu;
			//return tsMenu.Value
			//.PopulateMenuSections()
			//.MapMenuItemsToMenuSections()
			//.PopulateComboMeals()
			//.Build();
		}

		public TSMenu BuildMenuAsync(Result<ITSMenuBuilder> tsMenu, string rvcRef)
		{
			_logger.LogInformation("Building TS menu. . .");

			var tsMenuBuilder = tsMenu.Value
				.PopulateMenuSections(rvcRef);

			var sections = tsMenuBuilder.BuildMenuSections();
			foreach (var section in sections)
			{
				tsMenuBuilder
					.PopulateComboMeals(section, _isHalaal, _noShakes)
					.PopulateBeverages(section.Title);
			}

			if (!_noShakes)
				tsMenuBuilder.PopulateShakes();


			if (rvcRef == TSConstants.KioskRevenueCentre)
				tsMenuBuilder.PopulateDessert();

			tsMenuBuilder
				.PopulateOutlierProducts(_isHalaal)
				.PopulateComboMealVariants(_isHalaal, _noShakes);

			var menu = tsMenuBuilder.Build();
			_logger.LogInformation("Building of menu complete. . .");
			return menu;
		}

		public bool IsHalaalMenu(string menuType)
		{
			_isHalaal = menuType.Contains("Halaal");
			return menuType.Contains("Halaal");
		}

		public bool IncludeShakes(string menuType)
		{
			_noShakes = menuType.Contains("Shakes");
			return menuType.Contains("Shakes");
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

	}


}
