using CSharpFunctionalExtensions;
using Microsoft.Extensions.Logging;
using PoS;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Utilities.Interfaces;
using static Utilities.Enums;

namespace Utilities.MenuBase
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
			_noShakes = menuType.Contains(Constants.ShakeBeverage, StringComparison.OrdinalIgnoreCase);
			return menuType.Contains(Constants.ShakeBeverage, StringComparison.OrdinalIgnoreCase);
		}

		public bool IsPetBottleStore(string menuType)
		{
			_petBottle = menuType.Contains(TSConstants.PET, StringComparison.OrdinalIgnoreCase);
			return menuType.Contains(TSConstants.PET, StringComparison.OrdinalIgnoreCase);
		}

		public string RemoveMealSuffix(string mealName) => mealName.Replace("Meal", "").Trim();

		public ComboMealItems GetLowestDefaultItem(List<ComboMealItems> comboMealItems)
		{
			var lowestTag = comboMealItems?
						.SelectMany(item => item.Tags.Any() && item.Tags is not null ? item.Tags : Enumerable.Empty<string>())
						.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
						.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
						.FirstOrDefault() ?? string.Empty;

			return comboMealItems?.FirstOrDefault(item => item.Tags.Any(tag => tag.Contains(lowestTag))) ?? new ComboMealItems();
		}

		public List<Section> GetMenuSections(string menuType, TSMenu tsMenu)
		{
			return menuType.Contains(TSConstants.FullMenuType, StringComparison.OrdinalIgnoreCase)
				? tsMenu.Sections.Where(section => !section.IsBreakfast).ToList()
				: tsMenu.Sections;
		}

		public static IOrderedEnumerable<TSComboMeals> OrderComboMealsByTag(Section section)
		{
			return section.ComboMeals
								.OrderBy(meal =>
								{
									var tag = meal.Tags?.FirstOrDefault(e => e.StartsWith("03", StringComparison.OrdinalIgnoreCase));
									if (string.IsNullOrEmpty(tag)) return int.MaxValue;

									var parts = tag.Split('-');
									if (parts.Length >= 2 && int.TryParse(parts[1], out var order))
										return order;

									return int.MaxValue;
								});
		}

	}


}
