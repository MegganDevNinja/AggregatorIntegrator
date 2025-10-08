using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Kiosk.Menu;
using Microsoft.Extensions.Azure;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using Persistence;
using PoS;
using PoS.TransactionServices;
using PoS.TransactionServices.DTO;
using TransactionServices;
using Utilities.Services;
using static Utilities.Enums;
using AddOnReference = Kiosk.Menu.AddOnReference;
using Item = Kiosk.Menu.Item;
using Section = Kiosk.Menu.Section;

namespace Utilities
{
	public class TransactionServicesKioskMenuGenerator : TSMenuBase
	{
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly ITokenService _tokenService;
		private readonly IBlobClientService _blobService;
		private readonly ITSAuthenticationService _tsAuthenticationService;
		private readonly ITSMenuBuilder _menuBuilder;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly TSSignInService _signInService;
		private readonly Repository _repository;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private bool _classic;
		private readonly IVariantStrategyFactory _variantStrategyFactory;
		private readonly IKioskVariantBuilder _kioskVariantBuilder;


		private KioskMenu _kioskMenu = new KioskMenu();

		public TransactionServicesKioskMenuGenerator(ILogger<TransactionServicesKioskMenuGenerator> logger, TransactionService transactionService, 
			IOptions<MenuGenerationSettings> menuGenerationSettings, ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService,
			ITSAuthenticationService tsAuthenticationService, ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder, Repository repository,
			IVariantStrategyFactory variantStrategyFactory, IKioskVariantBuilder kioskVariantBuilder) 
			: base(logger, transactionService, menuBuilder, menuGeneratorBuilder)
		{
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_tokenService = tokenService;
			_blobService = blobClientService;
			_signInService = signInService;
			_tsAuthenticationService = tsAuthenticationService;
			_menuBuilder = menuBuilder;
			_menuGeneratorBuilder = menuGeneratorBuilder;
			_repository = repository;
			_variantStrategyFactory = variantStrategyFactory;
			_kioskVariantBuilder = kioskVariantBuilder;
		}


		public async Task<Result<string>> MenuGenerator(string storeId)
		{
			var tsStores = await _repository.GetStores();
			var tsMenu = await GetMenuAsync(storeId, TSConstants.KioskRevenueCentre); // Map StoreId in config to Store Idin MenuSumarry call

			if(tsMenu.IsFailure)
			{
				_logger.LogError("TS menu could not be retrieved, please try again...");
				return Result.Failure<string>("TS menu could not be retrieved, please try again...");
			}

			var menuDetail = tsStores.FirstOrDefault(x => x.BKId == storeId);

			if(menuDetail is null)
			{
				_logger.LogError($"Store with ID {storeId} not found in TS stores list.");
				return Result.Failure<string>($"Store with ID {storeId} not found in TS stores list.");
			}

			_kioskMenu = new KioskMenu();
			IsHalaalMenu(menuDetail?.MenuType);
			var customBuiltMenu = BuildMenuAsync(storeId, TSConstants.KioskRevenueCentre);

			var kioskMenu = JsonConvert.SerializeObject(PopulateKioskMenu(customBuiltMenu, menuDetail.MenuType));
			//System.IO.File.WriteAllText(@"C:\Users\Meggan.Diedericks\Desktop\Kiosk\TS-Output.json", kioskMenu);
			return kioskMenu;
		}



		private KioskMenu PopulateKioskMenu(TSMenu tsMenu, string menuType)
		{

			_kioskMenu.name = $"{MenuName} - {menuType}";
			_kioskMenu.menu_type = menuType;
			
			tsMenu = _menuGeneratorBuilder
			.InjectPopulatedMenu(tsMenu)
			.BuildMenu();

			bool standardOptionsCreated = false;
			bool standaloneOptionsCreated = false;
			var variantIdDictionary = new Dictionary<string, int>();
			var addons = new List<AddOnReference>();
			var options = new List<OptionReference>();
			var unconventionalAddons = new List<AddOnReference>();

			foreach (var section in tsMenu.Sections.OrderBy(section => section.OrderIndex))
			{
				standaloneOptionsCreated = false;
				var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };
				var groupedMeals = section.ComboMeals
						.GroupBy(meal => meal.Tags.FirstOrDefault(tag => tag.StartsWith("02-")) ?? "");

				foreach (var group in groupedMeals)
				{
					if (!string.IsNullOrEmpty(group?.Key) && section.StrippedTitle != KioskMenuSections.Favourites.Humanize())
					{
						menuSection.sub_categories.Add(new MenuSubCategory
						{
							sub_category_name = group.Key.Split("-")[2] ?? string.Empty,
							image_url = group.LastOrDefault()?.ImageUrl ?? string.Empty,
						});
					}

					foreach (var meal in group.OrderBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("03"))?.Split("-")[1]))
					{
						var id = _uniqueNumberGenerator.Next();

						if (!standardOptionsCreated && meal.IsStandardCombo)
							ConfigureStandardComboOptions(ref standardOptionsCreated, options, meal);

						if (!standaloneOptionsCreated && meal.IsStandaloneMeal && !meal.IsMegaKingBox)
							ConfigureStandaloneOptions(ref standaloneOptionsCreated, options, meal);
						
						if(!string.IsNullOrEmpty(group?.Key) && section.StrippedTitle != "Favourites")
						{
							var subCategoryName = group.Key.Split("-")[2];
							var subCategory = menuSection.sub_categories
								.FirstOrDefault(sc => sc.sub_category_name == subCategoryName);
							
							subCategory?.items.Add(new Item
							{
								name = meal.Name.Trim(),
								id = id,
								sku = _uniqueNumberGenerator.Next().ToString(),
								image_url = meal.ImageUrl,
								visible = true,
								description = meal.Description,
								variants = PopulateMealVariants(meal, addons, options),
							});
						}
						else
						{
							menuSection.items.Add(new Item
							{
								name = meal.Name.Trim(),
								id = id,
								sku = _uniqueNumberGenerator.Next().ToString(),
								image_url = meal.ImageUrl,
								visible = true,
								description = meal.Description,
								variants = PopulateMealVariants(meal, addons, options),
							});
						}
					}
				}

				AddMenuSection(menuSection);
			}
		
			_kioskMenu.condiments_checklist = new List<string>
			{
				"Coupons",
				"Family Meals",
				"Favourites"
			};

			return _kioskMenu;
		}

		private List<Kiosk.Menu.KioskVariant> PopulateMealVariants(TSComboMeals comboMeal, List<AddOnReference> addons, List<OptionReference> options)
		{
			var variants = new List<Kiosk.Menu.KioskVariant>();

			switch (comboMeal)
			{
				case { IsStandaloneMeal: true }:
					var standaloneStrategy = _variantStrategyFactory.GetStrategy<ISingleVariantCreationStrategy>(TSConstants.StandaloneMeal);
					variants.Add(standaloneStrategy?.Create(comboMeal, addons, _kioskMenu, options) ?? new KioskVariant());
					break;
				case { IsOutlierItem: true }:
				case { IsGroupedMeal: true }:
					var strategyName = comboMeal.IsOutlierItem ? TSConstants.Outlier : TSConstants.GroupedMeals;
					var outlierStrategy = _variantStrategyFactory.GetStrategy<IVariantListCreationStrategy>(strategyName);
					variants.AddRange(outlierStrategy?.Create(comboMeal, addons, _kioskMenu, options) ?? new List<KioskVariant>());
					break;
				default:
					var exclude = new HashSet<string> { TSConstants.StandaloneMeal, TSConstants.Outlier, TSConstants.GroupedMeals };
					variants.AddRange(_variantStrategyFactory
						.GetStrategies<ISingleVariantCreationStrategy>()
						.Where(s => !exclude.Contains(s.Name))
						.Select(s => s.Create(comboMeal, addons, _kioskMenu, options)));
					break;
			}

			return variants;
		}

		private void ConfigureStandardComboOptions(ref bool addonSectionCreated, List<OptionReference> options, TSComboMeals? meal)
		{
			var mainItem = meal?.ComboGroups?.FirstOrDefault();
			var sides = meal?.ComboGroups.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Sides))
				?? new ComboGroups();
			var sideCondiments = sides?.ComboMealItems?.FirstOrDefault()?.CondimentsGroups ?? new CondimentsGroups();
			var drinks = meal?.ComboGroups?.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Drinks))
				?? new ComboGroups();
			bool settingUpStandardOptions = true;

			if (meal.IsStandardCombo)
			{
				/// Medium combo options
				_kioskVariantBuilder
					.ConfigureOptions(sides, settingUpStandardOptions, _kioskMenu, TSConstants.Large, TSConstants.Medium, options)
					.ConfigureOptions(drinks, settingUpStandardOptions, _kioskMenu, TSConstants.Large, TSConstants.Medium, options);

				/// Large combo options
				_kioskVariantBuilder
					.ConfigureOptions(sides, settingUpStandardOptions, _kioskMenu, TSConstants.Medium, TSConstants.Large, options)
					.ConfigureOptions(drinks, settingUpStandardOptions, _kioskMenu, TSConstants.Medium, TSConstants.Large, options);
				
				addonSectionCreated = true;
			}
		}

		private void ConfigureStandaloneOptions(ref bool standaloneOptionsCreated, List<OptionReference> options, TSComboMeals? meal)
		{

			if (meal.IsStandaloneMeal)
			{
				var comboGroups = meal?.ComboGroups.Where(group => !group.IsMainGroup && !group.IsMainItem).ToList() ?? new List<ComboGroups>();

				var optionNames = comboGroups.Select(group =>
				{
					return group.Name switch
					{
						TSConstants.Sides => "Choose Your Side",
						TSConstants.Drinks => "Choose Your Drink",
						TSConstants.FriesSmall => "Choose Your Fries Small",
						_ => $"Choose Your {group.Name}"
					};
				});

				if (optionNames.Any(optionName => options.All(option => !option.name.Contains(optionName))))
				{
					_kioskVariantBuilder
					.ConfigureStandaloneOptions(comboGroups, options, (m) => _kioskMenu.options.Add(m), meal.IsTwoForDeal);
					standaloneOptionsCreated = true;
				}
			}
		}

		private void AddMenuSection(Section menuSection)
		{
			menuSection.image_url = menuSection?.items?.FirstOrDefault()?.image_url ?? menuSection?.sub_categories?.FirstOrDefault()?.image_url;
			if (menuSection.items.Any() || menuSection.sub_categories.Any())
			{
				_kioskMenu.sections.Add(menuSection);
				_kioskMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}
		}

	}
}
