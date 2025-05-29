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

			foreach (var section in tsMenuBuilder.BuildMenuSections())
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

	}


}
