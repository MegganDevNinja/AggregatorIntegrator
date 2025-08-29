using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Kiosk.Menu;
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
using Addon = Kiosk.Menu.Addon;
using AddonItem = Kiosk.Menu.AddonItem;
using AddOnReference = Kiosk.Menu.AddOnReference;
using Item = Kiosk.Menu.Item;
using Option = Kiosk.Menu.Option;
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
			var customBuiltMenu = BuildMenuAsync(tsMenu, TSConstants.KioskRevenueCentre);

			var kioskMenu = JsonConvert.SerializeObject(PopulateKioskMenu(tsMenu.Value.Build(), menuDetail.MenuType));
			System.IO.File.WriteAllText(@"C:\Users\Meggan.Diedericks\Desktop\Kiosk\TS-Output.json", kioskMenu);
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

				foreach (var meal in section.ComboMeals)
				{
					var id = _uniqueNumberGenerator.Next();

					if(!standardOptionsCreated && meal.IsStandardCombo)
						ConfigureStandardComboOptions(ref standardOptionsCreated, options, meal);

					if(!standaloneOptionsCreated && meal.IsStandaloneMeal)
						ConfigureStandaloneOptions(ref standaloneOptionsCreated, options, meal);

					menuSection.items.Add(new Item
					{
						name = meal.Name.EndsWith("Meal") ? RemoveMealSuffix(meal.Name).Trim() : meal.Name.Trim(),
						id = id,
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = meal.ImageUrl,
						visible = true,
						description = meal.Description,
						variants = PopulateMealVariants(meal, addons, options),
					});

					AddMenuSection(menuSection);
				}

				//var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };
				//var addonSections = new List<Section>();
				//bool unconventionalAddonsCreated = false;

				//var sectionMeals = _menuGeneratorBuilder.GetSectionItems(section)
				//.FormatSectionItems(section)
				//.BuildItems();

				//foreach(var meal in sectionMeals.Where(section => section.Key is not null))
				//{
				//	var comboMeals = meal.OfType<ComboMeals>().ToList();
				//	var drinks = meal.OfType<Drinks>().ToList();
				//	var desserts = meal.OfType<Dessert>().ToList();

				//	UnconventionalMeal = comboMeals?.FirstOrDefault()?.UnconventionalMeals.Any() ?? false;

				//	if (comboMeals.Any() || drinks.Any())
				//	{
				//		if (!addonSectionCreated)
				//		{
				//			addons = PopulateAddons(ref addonSectionCreated, addons, comboMeals?.FirstOrDefault());
				//			var addonSection = GenerateAddonSection(ref addonSectionCreated, variantIdDictionary, comboMeals?.FirstOrDefault(), section.StrippedTitle);
				//			addonSections.Add(addonSection);
				//		}

				//		if (!unconventionalAddonsCreated && UnconventionalMeal)
				//		{
				//			unconventionalAddons = PopulateAddons(unconventionalAddons, comboMeals.FirstOrDefault()?.UnconventionalMeals.ToList(), section.StrippedTitle);
				//			var addonSection = GenerateAddonSection(comboMeals.FirstOrDefault()?.UnconventionalMeals.ToList(), section.StrippedTitle, ref unconventionalAddonsCreated, variantIdDictionary);
				//			addonSections.Add(addonSection);
				//		}
				//	}
				//}
			}
		
			_kioskMenu.condiments_checklist = new List<string>
			{
				"Coupons",
				"Family Meals",
				"Favourites"
			};

			return _kioskMenu;
		}

		private List<Kiosk.Menu.KioskVariant> PopulateMealVariants(ComboMeals1 comboMeal, List<AddOnReference> addons, List<OptionReference> options)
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
					variants.AddRange(outlierStrategy?.Create(comboMeal, addons, _kioskMenu) ?? new List<KioskVariant>());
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

		private void ConfigureStandardComboOptions(ref bool addonSectionCreated, List<OptionReference> options, ComboMeals1? meal)
		{
			var mainItem = meal?.ComboGroups?.FirstOrDefault();
			var sides = meal?.ComboGroups.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Sides))
				?? new ComboGroups();
			var drinks = meal?.ComboGroups?.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Drinks))
				?? new ComboGroups();

			if (meal.IsStandardCombo)
			{
				/// Medium combo options
				_kioskVariantBuilder
					.ConfigureOptions(sides, _kioskMenu, TSConstants.Large, TSConstants.Medium, options)
					.ConfigureOptions(drinks, _kioskMenu, TSConstants.Large, TSConstants.Medium, options);

				/// Large combo options
				_kioskVariantBuilder
					.ConfigureOptions(sides, _kioskMenu, TSConstants.Medium, TSConstants.Large, options)
					.ConfigureOptions(drinks, _kioskMenu, TSConstants.Medium, TSConstants.Large, options);
				
				addonSectionCreated = true;
			}
		}

		private void ConfigureStandaloneOptions(ref bool standaloneOptionsCreated, List<OptionReference> options, ComboMeals1? meal)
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
						TSConstants.FriesSmall => "Choose Your Fries",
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

		private List<AddOnReference> PopulateAddons(ref bool addonSectionCreated, List<AddOnReference> addons, ComboMeals comboMeals)
		{
			if (!addonSectionCreated)
			{
				var variants = PopulateVariants(comboMeals);
				addons.AddRange(variants
					.Where(variant => variant.Sides is not null && variant.Sides.Any())
					.SelectMany(variant => CreateStandardMealAddon(variant.Sides, m => _kioskMenu.addons.Add(m), variant.Name))
					.ToList());
			}

			return addons;
		}

		private List<AddOnReference> PopulateAddons(List<AddOnReference> addons, List<ComboGroups> comboGroups, string section)
		{
			var options = GetOptions(comboGroups, section);
			var addonItems = GetAddons(comboGroups, options);

			addons.AddRange(CreateFamilyMealAddOn(addonItems, addon => _kioskMenu.addons.Add(addon)));

			return addons;
		}

		private static List<ComboGroups> GetOptions(List<ComboGroups> comboGroups, string section)
		{
			var combos = section.DehumanizeTo<MenuSections>() switch
			{
				MenuSections.FamilyMeals => comboGroups.Where(item => item.Name.Contains(TSConstants.KingDrink) || item.Name.Contains(TSConstants.Drinks)).ToList(),
				MenuSections.KidsJuniorMeals => comboGroups.Where(item => !item.IsMainGroup && !item.Name.Contains(TSConstants.Sides)).ToList(),
				MenuSections.KingValueMeals => comboGroups.Where(item => !item.Name.Contains(TSConstants.FriesSmall)).ToList(),
				MenuSections.Favourites => comboGroups.Where(item => item.Name.Contains(TSConstants.Drinks)).ToList(),
				_ => new List<ComboGroups>()
			};

			return combos;
		}

		private static List<ComboGroups> GetAddons(List<ComboGroups> comboGroups, List<ComboGroups> options)
		{
			return comboGroups.Except(options).ToList();
		}

		private Section GenerateAddonSection(ref bool addonSectionCreated, Dictionary<string, int> variantIdDictionary, ComboMeals meal, string section)
		{
			var variants = PopulateVariants(meal);
			var addonSection = new Section
			{
				id = _uniqueNumberGenerator.Next(),
				sku = "No Sku",
				name = $"Addons for Sides",
				availability = new Kiosk.Menu.Availability
				{
					status = "hidden"
				}
			};

			addonSection.items.AddRange(variants.Where(x => x.Sides is not null)
					.SelectMany(variant => variant.Sides.Select(side =>
					{
						var defaultPrice = variant.Sides.FirstOrDefault(price => price.IsDefault).Prices.FirstOrDefault().Price;
						var variantID = _uniqueNumberGenerator.Next();
						variantIdDictionary.TryAdd(side.MenuItemId, variantID);
						return new Item
						{
							name = side.Name,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							visible = true,
							variants = new List<Kiosk.Menu.KioskVariant>
									{
												new Kiosk.Menu.KioskVariant
												{
													name = side.Name,
													id = variantID,
													price = (int)Math.Truncate(side.Prices.FirstOrDefault().Price - defaultPrice),
													sku = side?.MenuItemId,
													options = CreateSideAddOnVariantOption(side.CondimentGroups, (m) => _kioskMenu.options.Add(m)),
													visible = false
												}
									}
						};
					})));

			addonSectionCreated = true;

			_kioskMenu.addons.ForEach(x =>
			{
				x.items.ForEach(item =>
				{
					variantIdDictionary.TryGetValue(item.sku.Split(":")[0].Trim(), out var newValue);
					if (newValue != 0)
					{
						item.variant_id = newValue;
					}

				});
			});
			return addonSection;
		}

		private Section GenerateAddonSection(List<ComboGroups> comboGroups, string section, ref bool unconventionalAddonsCreated, Dictionary<string, int> variantIdDictionary)
		{
			var options = GetOptions(comboGroups, section);
			var addons = GetAddons(comboGroups, options);
			variantIdDictionary = new Dictionary<string, int>();

			var addonSection = new Section
			{
				id = _uniqueNumberGenerator.Next(),
				sku = "No Sku",
				name = $"Addons for {section}",
				availability = new Kiosk.Menu.Availability
				{
					status = "hidden"
				}
			};

			foreach (var addon in addons)
			{
				addonSection.items.Add(new Item
				{
					name = addon.Name,
					id = _uniqueNumberGenerator.Next(),
					sku = _uniqueNumberGenerator.Next().ToString(),
					visible = true,
					variants = addon.ComboMealItems.Where(x => !string.IsNullOrEmpty(x.MenuItemName)).Select(x =>
					{
						var variantID = _uniqueNumberGenerator.Next();

						if (x.MenuRefId == "1013301" && addon.Name.Contains(TSConstants.FriesSmall))
						{
							variantIdDictionary.TryAdd($"{x.MenuRefId} : Small Fries Group", variantID);
						}
						else
						{
							variantIdDictionary.TryAdd(x.MenuRefId, variantID);
						}

						var defaultPrice = addon.ComboMealItems
						.Where(x => !string.IsNullOrEmpty(x.MenuItemName))?.FirstOrDefault(item => item.IsDefault || addon.IsTwoForDeal).ComboPrices.FirstOrDefault().Price;
						return new Kiosk.Menu.KioskVariant
						{
							name = x.MenuItemName,
							id = variantID,
							price = (decimal)Math.Round(MainAddOnItemPricing(x) - (decimal)defaultPrice, 2),
							sku = x?.MenuRefId.ToString(),
							options = CreateAddOnVarientOption(x, (m) => _kioskMenu.options.Add(m)),
							visible = true
						};
					}).ToList()
				});
			}

			unconventionalAddonsCreated = true;

			_kioskMenu.addons.Where(addon => !addon.name.Contains(TSConstants.Medium) && !addon.name.Contains(TSConstants.Large))
						.ToList().ForEach(x =>
						{
							if (x.name.Contains(TSConstants.FriesSmall))
							{
								x.items
									.ForEach(item =>
									{
										var sku = x.name.Contains(TSConstants.FriesSmall) && item.sku.Split(":")[0].Trim() == "1013301"
										? $"{item.sku.Split(":")[0].Trim()} : Small Fries Group"
										: item.sku.Split(":")[0].Trim();
										if (variantIdDictionary.TryGetValue(sku, out var newValue) && newValue != 0)
										{
											item.variant_id = newValue;
										}
									});
							}
							else
							{
								x.items.ForEach(item =>
								{
									variantIdDictionary.TryGetValue(item.sku.Split("--")[0].Split(":")[0].Trim(), out var newValue);
									if (newValue != 0)
									{
										item.variant_id = newValue;
									}

								});
							}

						});

			return addonSection;
		}

		private static List<Meal> PopulateVariants(ComboMeals? comboMeal)
		{
			return new List<Meal>
				{
					comboMeal?.ALaCarte ?? new Meal(),
					comboMeal?.MediumMeal ?? new Meal(),
					comboMeal?.LargeMeal ?? new Meal()
				};
		}

		private List<Kiosk.Menu.OptionReference> CreateSideAddOnVariantOption(CondimentsGroups condimentGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var sideItemOptions = condimentGroups != null ? SideItemOptions(condimentGroups) : new List<Option>();
			sideItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(sideItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			return optionList;
		}

		private List<Option> SideItemOptions(CondimentsGroups condimentGroups)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentGroups.Condiments)
			{

				Kiosk.Menu.Option category = new Kiosk.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (decimal)condimentItem?.Prices?.FirstOrDefault()?.Price : (decimal)0.00,
						});
					}

				}
				options.Add(category);
			}

			return options;
		}

		//private List<Kiosk.Menu.OptionReference> CreateAddOnVarientOption(ComboMealItems comboMeal, Action<Kiosk.Menu.Option> addOptionToMenu)
		//{
		//	var optionList = new List<Kiosk.Menu.OptionReference>();
		//	var mainItemOptions = comboMeal != null ? MainItemOptions(comboMeal.CondimentsGroups, null, null, comboMeal.MenuItemName) : new List<Option>();
		//	mainItemOptions.ForEach(option => addOptionToMenu(option));
		//	optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
		//	return optionList;

		//}

		private List<AddOnReference> CreateStandardMealAddon(List<Sides> sideAddons, Action<Addon> addOptionToMenu, string variantName)
		{
			var addOnList = new List<AddOnReference>();

			var itemAddOns = StandardMealSideAddOns(sideAddons, variantName) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<Kiosk.Menu.Addon> StandardMealSideAddOns(List<Sides> sides, string variantName)
		{
			List<Addon> addons = new List<Addon>();

			Kiosk.Menu.Addon addonGroup = new Kiosk.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = $"{variantName.Replace("Meal", "").Trim()} Sides",
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Choose Your Side",
				price_modifier = "HIGHEST_PRICE"
			};

			foreach (var side in sides)
			{
				var defaultPrice = sides?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price;
				addonGroup.items.Add(new Kiosk.Menu.AddonItem()
				{
					id = _uniqueNumberGenerator.Next(),
					variant_id = 0,
					sku = $"{side.MenuItemId} : {side.Prices?.FirstOrDefault()?.Price}",
					send_down_extras = true,
					send_down_options = true,
					price = (decimal)(side.Prices.FirstOrDefault().Price - defaultPrice)
				});
			}

			addons.Add(addonGroup);

			return addons;
		}

		private void ComboMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			DefaultComboMeals(tsMenu, section, menuSection);
			KingBoxMealGeneration(tsMenu, section, menuSection);
		}

		private void DefaultComboMeals(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			var groupedComboMeals = section.SectionItems
							.Where(item => item.Tags != null && item.Tags.Any(tag => !tag.Contains("KingBox")) && item.Tags.Count > 1 
							|| item.Tags.Any(tag => tag == section.Title))
							.GroupBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("02")))
							.Select(meal => new
							{
								Key = meal.Key,
								OrderedItems = meal.Where(item => !item.ItemName.Contains("King Box"))
										.OrderBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("03")))
							})
							.SelectMany(group => group.OrderedItems
								.Join(tsMenu.ComboMeals,
									  sectionItem => sectionItem.ItemName,
									  comboMeal => comboMeal.Name,
									  (sectionItem, comboMeal) => new 
									  {
										  Section = !string.IsNullOrEmpty(group.Key) ? Regex.Replace(group.Key, @"[\d-]", "").Replace("Piece", "").Trim() : comboMeal.Name,
										  ComboMeal = comboMeal
									  }))
							.GroupBy(x => x.Section)
							.ToLookup(
								g => g.Key,
								g => g.Select(cm => cm.ComboMeal)
									  .SelectMany(meal => new[] { meal.LargeMeal, meal.MediumMeal, meal.ALaCarte },
										  (x, z) => new { x.Name, Meal = z })
									  .Where(x => x.Meal is not null)
									  .ToLookup(cm => cm.Name, cm => cm.Meal)
									  
							);


			if(section.StrippedTitle == KioskMenuSections.Favourites.Humanize())
			{
				groupedComboMeals = section.SectionItems.Where(item => item.ItemName.Contains(TSConstants.VeganRoyale))
					.Join(tsMenu.ComboMeals,
									  sectionItem => sectionItem.ItemName,
									  comboMeal => comboMeal.Name,
									  (sectionItem, comboMeal) => new
									  {
										  Section = comboMeal.Name,
										  ComboMeal = comboMeal
									  })
							.GroupBy(x => x.Section)
							.ToLookup(x => 
							x.Key,
							x => x.Select(cm => cm.ComboMeal)
									  .SelectMany(meal => new[] { meal.LargeMeal, meal.MediumMeal, meal.ALaCarte },
										  (x, z) => new { x.Name, Meal = z })
									  .Where(x => x.Meal is not null)
									  .ToLookup(cm => cm.Name, cm => cm.Meal));
			}

			if(section.Title.Contains("Sides & Dips"))
			{
				tsMenu.OutlierProducts.Reverse();
				var fries = tsMenu.OutlierProducts
				.GroupBy(product => TSConstants.DessertExclusions.Replace(product.Name, "").Trim())
				.Select(y => new
				{
					Key = y.Key,
					Items = y.Select(x => x)
					.ToLookup(p => TSConstants.DessertExclusions.Replace(p.Name, ""), p => p)
				})
				.ToLookup(x => x.Key, x => x.Items);

				groupedComboMeals = groupedComboMeals.Concat(fries)
					.SelectMany(group => group, (outerGroup, innerGroup) => new { outerGroup.Key, InnerGroup = innerGroup })
					.ToLookup(x => x.Key, x => x.InnerGroup);
			}

			var addOnSection = CreateAddOnSection(section.Title);

			foreach (var item in groupedComboMeals.Where(x => x.Key is not null).Select(y => y))
			{
				var mapSkuToVariantId = new Dictionary<string, int>();
				var meals = item?.FirstOrDefault()?.Select(x => x);
				var variantCount = item.SelectMany(x => x).Count();

				if (variantCount > 1)
				{
					foreach (var meal in meals)
					{
						addOnSection.items.Add(new Item
						{
							name = meal.Key.Replace("Meal", "").Trim(),
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							visible = true,
							variants = meal.Select(x =>
							{
								var variantId = _uniqueNumberGenerator.Next();
								var sku = string.IsNullOrEmpty(x.Id)
								? x.ALaCarte.MenuItemId
								: x.Name.Contains(TSConstants.Large)
								? $"{x.Id} - {x.ALaCarte.MenuItemId} - L"
								: $"{x.Id} - {x.ALaCarte.MenuItemId}";

								if (!mapSkuToVariantId.ContainsKey(sku))
								{
									mapSkuToVariantId.Add(sku, variantId);
								}

								var name = section.Title.Contains("Sides & Dips") && x.Name.Contains(TSConstants.Only)
									? $"{meal.Key.Replace("Meal", "").Trim()} {TSConstants.Only}"
									: x.Name.Contains(TSConstants.Only)
									? $"{meal.Key.Replace("Meal", "").Trim()}"
									: x.Name.Contains(TSConstants.Medium)
									? TSConstants.Medium
									: TSConstants.LargeMealTitle;
								var subtitle = x.Name.Contains(TSConstants.Only)
									? string.Empty
									: x.Name.Contains(TSConstants.Medium)
									? TSConstants.MediumMealSubtitle
									: TSConstants.LargeMealSubtitle;

								var printName = x.Name.Contains(TSConstants.Only)
									? $"{x.ALaCarte.Name}"
									: $"{x.ALaCarte.Name} ({name.Replace("Meal", "").Trim()})";

								return new Kiosk.Menu.KioskVariant
								{
									name = name,
									subtitle = subtitle,
									id = variantId,
									print_name = printName,
									sku = sku,
									image_url = x.ALaCarte.ImageUrl,
									options = CreateComboAddOnVariantOption(x, m => _kioskMenu.options.Add(m)),
									visible = true,
									price = GetVariantPrice(x),
									ordering_price = x.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice
								};
							}).ToList()
						});
					}
				}

				menuSection.items.Add(new Item
				{
					name = item.Key.Replace("Meal", "").Trim(),
					id = _uniqueNumberGenerator.Next(),
					sku = _uniqueNumberGenerator.Next().ToString(),
					image_url = item
							.SelectMany(x => x)
							.Select(y => y?.LastOrDefault(z => z?.ALaCarte?.ImageUrl is not null))
							.FirstOrDefault()?.ALaCarte?.ImageUrl,
					visible = true,
					description = section.StrippedTitle != KioskMenuSections.KingValueMeals.Humanize() 
					? item
							.SelectMany(x => x)
							.Select(y => y.FirstOrDefault(z => z.ALaCarte.ImageUrl is not null))
							.FirstOrDefault().ALaCarte.Description
							: string.Empty,
					has_sub_menu = item.SelectMany(x => x).Count() > 1,
					variants = variantCount > 1 ? item.SelectMany(meal => meal.Select(y =>
					{
						return new Kiosk.Menu.KioskVariant
						{
							name = y.Key.Replace("Meal", "").Trim(),
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = y.Where(x => x.ALaCarte is not null).LastOrDefault().ALaCarte.ImageUrl,
							_default = true,
							visible = true,
							addons = CreateComboMealAddOn(y.ToList(), (m) => _kioskMenu.addons.Add(m), mapSkuToVariantId)
						};
					})).ToList() : new List<Kiosk.Menu.KioskVariant>(),
					mealOptions = variantCount < 2 ? GenerateMealOptions(item, item.Key, section.StrippedTitle) : new List<MealOptions>()
				});
			}

			if (addOnSection.items.Any())
			{
				_kioskMenu.variants.Add(addOnSection);
				_kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}

			AddMenuSection(menuSection);
		}

		private List<MealOptions> GenerateMealOptions(IGrouping<string, ILookup<string, Meal>> items, string alacarteItemName, string sectionTitle)
		{
			var mealOptions = new List<MealOptions>();

			var options = items
						.SelectMany(meal => meal)
						.SelectMany(y => y);

			foreach (var item in options)
			{
				if (item.ALaCarte is null)
					continue;

				var isKingValueAlacarte = sectionTitle == KioskMenuSections.KingValueMeals.Humanize();

				var sku = string.IsNullOrEmpty(item.Id)
					? item.ALaCarte.MenuItemId
					: item.Name.Contains(TSConstants.Large)
					? $"{item.Id} - {item.ALaCarte.MenuItemId} - L"
					: $"{item.Id} - {item.ALaCarte.MenuItemId}";

				var name = item.Name.Contains(TSConstants.Only) || item.Name.Contains(TSConstants.Fries)
									? item.ALaCarte.Name.Contains(TSConstants.Fries) || item.ALaCarte.Name.Contains(TSConstants.MozzarellaSticks) 
									? item.ALaCarte.Name : $"{item.ALaCarte.Name}"
									: item.Name.Contains(TSConstants.Medium)
									? TSConstants.Medium
									: isKingValueAlacarte
									? alacarteItemName.Replace("Meal", "")
									: TSConstants.LargeMealTitle;

				var subtitle = item.Name.Contains(TSConstants.Medium) && !item.Name.Contains(TSConstants.Fries)
					? TSConstants.MediumMealSubtitle
					: item.Name.Contains(TSConstants.Fries) || item.Name.Contains(TSConstants.Only) || isKingValueAlacarte
					? string.Empty
					: TSConstants.LargeMealSubtitle;

				var printName = item.Name.Contains(TSConstants.Only) || item.Name.Contains(TSConstants.Fries)
									? $"{item.ALaCarte.Name}"
									: isKingValueAlacarte
									? alacarteItemName.Replace("Meal", "")
									: $"{item.ALaCarte.Name}({name.Replace("Meal", "").Trim()})";


				var mealOption = new MealOptions
				{
					id = _uniqueNumberGenerator.Next(),
					name = name,
					subtitle = subtitle,
					print_name = printName,
					image_url = item.ALaCarte.ImageUrl,
					sku = sku,
					options = CreateComboAddOnVariantOption(item, m => _kioskMenu.options.Add(m)),
					price = GetVariantPrice(item),
					ordering_price = item.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice
				};

				mealOptions.Add(mealOption);
			}

			return mealOptions;
		}

		private List<MealOptions> GenerateKidsMealOptions(IGrouping<string, List<ComboGroups>> items)
		{
			var mealOptions = new List<MealOptions>();

			var options = items
						.SelectMany(meal => meal);

			var mealOption = new MealOptions
			{
				name = items.Key,
				id = _uniqueNumberGenerator.Next(),
				price = AlternativeMainItemPricing(options.ToList()),
				ordering_price = options.Where(x => x.IsMainItem).FirstOrDefault().ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().FormattedPrice,
				sku = $"{options.FirstOrDefault().ComboMealId} - {options.FirstOrDefault().ComboMealItems.FirstOrDefault().MenuRefId} - #{GenerateUniqueNumber(items.Key)}#",
				options = CreateKidsMealOption(options.ToList(), (m) => _kioskMenu.options.Add(m)),
				image_url = options.FirstOrDefault().ImageUrl 
			};

			mealOptions.Add(mealOption);

			return mealOptions;
		}

		private static long GenerateUniqueNumber(string input)
		{
			if (string.IsNullOrEmpty(input))
			{
				throw new ArgumentException("Input cannot be null or empty.", nameof(input));
			}

			using var sha256 = SHA256.Create();
			byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(input));
			long uniqueNumber = BitConverter.ToInt16(hashBytes, 0);
			return uniqueNumber;
		}

		private void FamilyMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			//DefaultFamilyMeals(tsMenu, section, menuSection);
			KingBoxMealGeneration(tsMenu, section, menuSection);
		}

		//private void DefaultFamilyMeals(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		//{
		//	var groupedFamilyComboMeals = tsMenu.ComboMeals
		//							.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.FamilyCombos.Any())
		//							.SelectMany(x => new[] { x.FamilyCombos },
		//										 (x, meal) => new { x.Name, Meal = meal })
		//							.ToLookup(
		//								x => x.Name,
		//								x => x.Meal
		//							);

		//	if (groupedFamilyComboMeals.Any())
		//	{
		//		var addOnSection = CreateAddOnSection(section.Title);
		//		//Family Meals Logic
		//		foreach (var familyMeal in groupedFamilyComboMeals.Where(x => x.Key is not null))
		//		{
		//			var familyMealFlattened = familyMeal.SelectMany(x => x).ToList();
		//			var options = familyMealFlattened.Where(x => x.Name.Contains("Fries") || x.Name.Contains("Drink")).ToList();
		//			var addOns = familyMealFlattened.Except(options).ToList();

		//			foreach (var meal in addOns)
		//			{
		//				var comboMealItems = !_classic
		//					? meal.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
		//					: meal.ComboMealItems;

		//				addOnSection.items.Add(new Item
		//				{
		//					name = meal.Name,
		//					id = _uniqueNumberGenerator.Next(),
		//					sku = _uniqueNumberGenerator.Next().ToString(),
		//					visible = true,
		//					image_url = meal.ImageUrl,
		//					variants = comboMealItems.Select(x =>
		//					{
		//						return new Kiosk.Menu.Variant
		//						{
		//							name = x.MenuItemName,
		//							id = _uniqueNumberGenerator.Next(),
		//							price = (int)Math.Truncate(MainAddOnItemPricing(x)),
		//							ordering_price = x?.ComboPrices?.FirstOrDefault()?.FormattedPrice,
		//							sku = x?.MenuRefId.ToString(),
		//							options = CreateAddOnVarientOption(x, (m) => _kioskMenu.options.Add(m)),
		//							visible = true
		//						};
		//					}).ToList()
		//				});
		//			}

		//			menuSection.items.Add(new Item
		//			{
		//				name = familyMeal.Key,
		//				id = _uniqueNumberGenerator.Next(),
		//				sku = _uniqueNumberGenerator.Next().ToString(),
		//				image_url = familyMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
		//				description = familyMeal.FirstOrDefault()?.FirstOrDefault()?.Description,
		//				visible = true,
		//				variants = familyMeal.Select(x =>
		//				{
		//					var mapSkuToVariantId = PopulateSkuToVariantId(_kioskMenu);
		//					return new Kiosk.Menu.Variant
		//					{
		//						name = familyMeal.Key,
		//						id = _uniqueNumberGenerator.Next(),
		//						price = MainFamilyMealItemPricing(x),
		//						sku = x.FirstOrDefault().ComboMealId,
		//						image_url = familyMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
		//						options = CreateFamilyMealOption(familyMealFlattened, (m) => _kioskMenu.options.Add(m)),
		//						visible = true,
		//					};
		//				}).ToList()
		//			});
		//		}

		//		if (addOnSection.items.Any())
		//		{
		//			_kioskMenu.variants.Add(addOnSection);
		//			_kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
		//		}

		//		AddMenuSection(menuSection);
		//	}
		//}

		private void FavouritesMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			KingBoxMealGeneration(tsMenu, section, menuSection);
			//CouponMealGeneration(tsMenu, section, menuSection);

			if(section?.StrippedTitle == KioskMenuSections.KingValueMeals.Humanize() || section?.StrippedTitle == KioskMenuSections.Favourites.Humanize())
				DefaultComboMeals(tsMenu, section, menuSection);
		}

		private void KingBoxMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			
			var groupedKingBoxComboMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingBoxMeals.Any())
						.SelectMany(x => new[] { x.KingBoxMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

			if (section?.StrippedTitle == KioskMenuSections.KingValueMeals.Humanize())
			{
				groupedKingBoxComboMeals = tsMenu.ComboMeals
											.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingValueMeals.Any())
											.SelectMany(x => new[] { x.KingValueMeals },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);
			}

			if (groupedKingBoxComboMeals.Any())
			{
				foreach (var meal in groupedKingBoxComboMeals.Where(x => x.Key is not null))
				{
					menuSection.items.Add(new Item
					{
						name = meal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						variants = meal.Select(x => new Kiosk.Menu.KioskVariant
						{
							name = meal.Key,
							id = _uniqueNumberGenerator.Next(),
							price = AlternativeMainItemPricing(x),
							ordering_price = x.FirstOrDefault().ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().FormattedPrice,
							sku = $"{x.FirstOrDefault().ComboMealId} - {x.FirstOrDefault().ComboMealItems.FirstOrDefault().MenuRefId} - #{GenerateUniqueNumber(meal.Key)}#",
							image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
							options = CreateKingBoxMealOption(x, (m) => _kioskMenu.options.Add(m))
						}).ToList()
					});
				}
				if (section?.StrippedTitle != KioskMenuSections.ChickenBurgers.Humanize() 
					&& section?.StrippedTitle != KioskMenuSections.FamilyMeals.Humanize()
					&& section?.StrippedTitle != KioskMenuSections.KingValueMeals.Humanize())
				{
					AddMenuSection(menuSection);
				}

			}

		}

		private void KidsMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{

			var sectionItemOrder = section.SectionItems
									.OrderBy(si => si.Tags.Last())
									.Select((si, index) => new { si.ItemName, Index = index })
									.ToDictionary(si => si.ItemName, si => si.Index);

			var groupedKidsJuniorMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KidsJuniorMeals.Any())
						.SelectMany(x => new[] { x.KidsJuniorMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						.OrderBy(group => sectionItemOrder.ContainsKey(group.Name) ? sectionItemOrder[group.Name] : int.MaxValue)
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);


			if (groupedKidsJuniorMeals.Any())
			{
				foreach (var meal in groupedKidsJuniorMeals.Where(x => x.Key is not null))
				{
					var kidMealsFlattened = meal.SelectMany(x => x).ToList();

					menuSection.items.Add(new Item
					{
						name = meal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						has_sub_menu = false,
						mealOptions = GenerateKidsMealOptions(meal)
					});
				}

				AddMenuSection(menuSection);

			}
		}
		private void BeveragesGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{

			var mapSkuToVariantId = new Dictionary<string, int>();
			
			var beverages = tsMenu.Beverages
								.Where(x => x.DrinkTags.Count > 2)
								.GroupBy(z => z.DrinkTags.FirstOrDefault(tag => tag.StartsWith("02")))
								.Select(y => new
								{
									Key = y.Key,
									Drinks = y
									.OrderBy(z => z.DrinkTags.FirstOrDefault(p => p.StartsWith("03"))).ToList()
								});

			if (beverages.Any())
			{
				var addOnSection = CreateAddOnSection(section.Title);
				foreach (var drink in beverages)
				{
					if (drink.Key.StartsWith("02"))//TODO : Find better way to do this in the Linq above
					{
						var groupedDrinks = drink.Drinks.OrderBy(z => z.DrinkTags.LastOrDefault()).GroupBy(x => TSConstants.KioskBeverageExclusions.Replace(x.Name, "").Trim()).ToList();

						addOnSection.items.Add(new Item
						{
							name = drink.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							visible = true,
							variants = drink.Drinks.Select(x =>
							{
								var variantId = _uniqueNumberGenerator.Next();

								if (!mapSkuToVariantId.ContainsKey(x.MenuItemId))
								{
									mapSkuToVariantId.Add(x.MenuItemId, variantId);
								}

								return new Kiosk.Menu.KioskVariant
								{
									name = x.Name,
									id = variantId,
									sku = x.MenuItemId,
									image_url = x.ImageUrl,
									visible = true,
									price = x.Prices.FirstOrDefault() is not null ? (decimal)x.Prices?.FirstOrDefault()?.FormattedPrice : default,
									ordering_price = x.Prices?.FirstOrDefault()?.FormattedPrice
								};
							}).ToList()
						});

						menuSection.items.Add(new Item
						{
							name = Regex.Replace(drink.Key, @"[\d-]", ""),
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							has_identical_display = true,
							image_url = drink.Drinks.FirstOrDefault()?.ImageUrl,
							visible = true,
							description = drink.Drinks.FirstOrDefault()?.Description,
							variants = groupedDrinks.Select(y =>  
							{
								return new Kiosk.Menu.KioskVariant
								{
									name = $"{y.Key}",
									id = _uniqueNumberGenerator.Next(),
									price = default,
									sku = _uniqueNumberGenerator.Next().ToString(),
									_default = false,
									has_identical_display = true,
									image_url = y.FirstOrDefault().ImageUrl,
									addons = CreateBeveragesAddOn(y.ToList(), (m) => _kioskMenu.addons.Add(m),mapSkuToVariantId)
								};
							}).ToList()
						});
					}
				}

				if (addOnSection.items.Any())
				{
					_kioskMenu.variants.Add(addOnSection);
					_kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

				AddMenuSection(menuSection);
			}
		}

		private void DessertGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			var mapSkuToVariantId = new Dictionary<string, int>();
			var desserts = tsMenu.Desserts
				.Where(x => x != null && section.SectionItems.Any(y => y.ItemName == x.Name) && x.Tags is not null)
				.GroupBy(x => x.Tags.FirstOrDefault(tag => tag.StartsWith("02")))
				.Select(dessert => new
				{
					Key = dessert.Key,
					Desserts = dessert.OrderBy(x => x.Tags.FirstOrDefault(tag => tag.StartsWith("03"))).ToList()
				});


			if (desserts.Any())
			{
				var addonSection = CreateAddOnSection("02-02-Shakes");
				foreach (var dessert in desserts.Where(x => x.Key is not null))
				{
					if (dessert.Key.Contains("Shakes"))
					{
						addonSection.items.Add(new Item
						{
							name = Regex.Replace(dessert.Key, @"[\d-]", ""),
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = dessert.Desserts.FirstOrDefault()?.ImageUrl,
							visible = true,
							description = dessert.Desserts.FirstOrDefault()?.Description,
							variants = dessert.Desserts.GroupBy(y => TSConstants.KioskBeverageExclusions.Replace(y.Name, "").Trim())
							.SelectMany(variants =>
							{
								var variantList = new List<Kiosk.Menu.KioskVariant>();
								foreach (var variant in variants)
								{
									var variantId = _uniqueNumberGenerator.Next();

									if (!mapSkuToVariantId.ContainsKey(variant.MenuItemId))
									{
										mapSkuToVariantId.Add(variant.MenuItemId, variantId);
									}

									var shakeVariant = new Kiosk.Menu.KioskVariant
									{
										name = variant.Name,
										id = variantId,
										price = variant.Prices.FirstOrDefault()?.FormattedPrice,
										sku = $"{variant.MenuItemId}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}",
										_default = false,
										has_identical_display = true,
										image_url = variant.ImageUrl,
										ordering_price = variant.Prices.FirstOrDefault()?.FormattedPrice
									};

									variantList.Add(shakeVariant);
								}

								return variantList;
							}).ToList()
						});
					}

					menuSection.items.Add(new Item
					{
						name = Regex.Replace(dessert.Key, @"[\d-]", ""),
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = dessert.Desserts.FirstOrDefault()?.ImageUrl,
						visible = true,
						description = dessert.Desserts.FirstOrDefault()?.Description,
						variants = !dessert.Key.Contains("Shakes")
						? dessert.Desserts
						.Select(x => new Kiosk.Menu.KioskVariant
						{
							name = x.Name,
							id = _uniqueNumberGenerator.Next(),
							price = x.Prices.Any() ? x.Prices.FirstOrDefault()?.FormattedPrice : 0,
							ordering_price = x.Prices.FirstOrDefault()?.FormattedPrice,
							sku = x.MenuItemId,
							image_url = x.ImageUrl,
							options = x.CondimentsGroups.Condiments.Any()
							? CreateDessertOptions(x, (m) => _kioskMenu.options.Add(m)) 
							: new List<Kiosk.Menu.OptionReference>(),
						}).ToList()
						: dessert.Desserts.GroupBy(y => TSConstants.KioskBeverageExclusions.Replace(y.Name, "").Trim())
						.Select(x => new Kiosk.Menu.KioskVariant
						{
							name = x.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = x.FirstOrDefault()?.ImageUrl,
							addons = CreateDessertShakeAddOn(x.ToList(), (m) => _kioskMenu.addons.Add(m), mapSkuToVariantId)
						}).ToList()
					});
				}

				if (addonSection.items.Any())
				{
					_kioskMenu.variants.Add(addonSection);
					_kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

				AddMenuSection(menuSection);
			}
		}



		//private void CouponMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		//{
		//	var groupedCouponMeals = tsMenu.ComboMeals
		//									.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.CouponMeals.Any())
		//									.SelectMany(x => new[] { x.CouponMeals },
		//												 (x, meal) => new { x.Name, Meal = meal })
		//									.ToLookup(
		//										x => x.Name,
		//										x => x.Meal
		//									);

		//	if (groupedCouponMeals.Any())
		//	{
		//		var addOnSection = CreateAddOnSection(section.Title);
		//		foreach (var couponMeal in groupedCouponMeals.Where(x => x.Key is not null))
		//		{
		//			var flattenedCouponMeal = _menuGenerationSettings.Coupons.Any(couponMeal.Key.Contains)
		//				|| couponMeal.Key.Contains("2")
		//				? couponMeal.SelectMany(x => x).ToList()
		//				: new List<ComboGroups>();

		//			var options = flattenedCouponMeal.Where(x => x.Name.Contains("Fries") || x.Name.Contains("Sides") || x.Name.Contains("Drink")).ToList();
		//			var addOns = flattenedCouponMeal.Except(options).ToList();

		//			foreach (var meal in addOns)
		//			{
		//				addOnSection.items.Add(new Item
		//				{
		//					name = meal.Name,
		//					id = _uniqueNumberGenerator.Next(),
		//					sku = _uniqueNumberGenerator.Next().ToString(),
		//					visible = true,
		//					image_url = meal.ImageUrl,
		//					variants = meal.ComboMealItems.Select(x =>
		//					{
		//						return new Kiosk.Menu.Variant
		//						{
		//							name = x.MenuItemName,
		//							id = _uniqueNumberGenerator.Next(),
		//							price = (int)Math.Truncate(MainAddOnItemPricing(x)),
		//							sku = x?.MenuRefId.ToString(),
		//							options = CreateAddOnVarientOption(x, (m) => _kioskMenu.options.Add(m)),
		//							visible = true

		//						};
		//					}).ToList()
		//				});
		//			}


		//			menuSection.items.Add(new Item
		//			{
		//				name = couponMeal.Key,
		//				id = _uniqueNumberGenerator.Next(),
		//				sku = _uniqueNumberGenerator.Next().ToString(),
		//				image_url = couponMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
		//				visible = true,
		//				description = couponMeal.FirstOrDefault()?.FirstOrDefault()?.Description,
		//				variants = couponMeal.Select(x =>
		//				{
		//					var mealPrice = CouponMainItemPricing(x);
		//					var mapSkuToVariantId = PopulateSkuToVariantId(_kioskMenu);
		//					return new Kiosk.Menu.Variant
		//					{
		//						name = couponMeal.Key,
		//						id = _uniqueNumberGenerator.Next(),
		//						price = mealPrice,
		//						sku = x.Select(y => y.ComboMealId).FirstOrDefault(),
		//						_default = true,
		//						visible = true,
		//						image_url = couponMeal.FirstOrDefault()?.FirstOrDefault().ImageUrl,
		//						options = CreateCouponMealOption(flattenedCouponMeal, mealPrice, (m) => _kioskMenu.options.Add(m))
		//					};
		//				}).ToList()
		//			});
		//		}
		//		if (addOnSection.items.Any())
		//		{
		//			_kioskMenu.variants.Add(addOnSection);
		//			_kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
		//		}

		//		if (section.StrippedTitle != KioskMenuSections.Favourites.Humanize() && section.StrippedTitle != KioskMenuSections.KingValueMeals.Humanize())
		//		{
		//			AddMenuSection(menuSection);
		//		}
		//	}
		//}

		private Dictionary<string, int> PopulateSkuToVariantId(KioskMenu kioskMenu)
		{
			var menuSkuToVariantId = new Dictionary<string, int>();
			foreach (var section in kioskMenu.sections)
			{
				foreach (var item in section.items)
				{
					foreach (var variant in item.variants)
					{
						if (!menuSkuToVariantId.ContainsKey(variant.sku))
						{
							menuSkuToVariantId.Add(variant.sku, variant.id);
						}
					}
				}
			}
			return menuSkuToVariantId;
		}

		private decimal CouponMainItemPricing(List<ComboGroups> comboGroup)
		{
			var defaultMainItems = comboGroup.Where(x => !x.Name.Contains(TSConstants.Fries) && !x.Name.Contains(TSConstants.Drinks) && !x.Name.Contains(TSConstants.Sides)
			&& !x.ComboMealItems.Any(x => x.Tags is not null && x.Tags.Any(tag => tag.Contains("Beverages") || tag.Contains("Sides"))));

			var defaultMainItemsPrice = CalculateDefaultMainItemsPrice(comboGroup, defaultMainItems);

			var defaultSideDrinkPrices = GetDefaultSidesDrinksPrices(comboGroup, defaultMainItems);

			if (!defaultSideDrinkPrices.Any())
			{
				defaultSideDrinkPrices = GetAllSidesDrinksPrices(comboGroup, defaultMainItems);
			}

			defaultSideDrinkPrices.Add(defaultMainItemsPrice);
			return defaultSideDrinkPrices.Sum();
		}

		private static List<decimal> GetAllSidesDrinksPrices(List<ComboGroups> comboGroup, IEnumerable<ComboGroups> defaultMainItems)
		{
			return comboGroup.Except(defaultMainItems)
								.Select(group => group.ComboMealItems.FirstOrDefault())
								.SelectMany(item => item.ComboPrices.Select(price => price.FormattedPrice))
								.ToList();
		}

		private static List<decimal> GetDefaultSidesDrinksPrices(List<ComboGroups> comboGroup, IEnumerable<ComboGroups> defaultMainItems)
		{
			var unconventionalGroups = comboGroup.Where(group => group.UnconventionalCouponGroup)
				.SelectMany(group => group.ComboMealItems.SelectMany(prices => prices.ComboPrices.Select(price => price.FormattedPrice))).ToList();

			return comboGroup.Any(x => x.Name.Contains(TSConstants.Large))
							? comboGroup.Except(defaultMainItems)
								.SelectMany(group => group.ComboMealItems)
								.Where(item => item.Tags is not null && item.IsLargeDefault)
								.SelectMany(item => item.ComboPrices.Select(x => x.FormattedPrice))
								.ToList().Concat(unconventionalGroups).ToList()
							: comboGroup.Except(defaultMainItems)
								 .SelectMany(group => group.ComboMealItems)
								 .Where(item => item.Tags is not null && item.IsMediumDefault)
								 .SelectMany(item => item.ComboPrices.Select(price => price.FormattedPrice))
								 .ToList().Concat(unconventionalGroups).ToList();
		}

		private decimal CalculateDefaultMainItemsPrice(List<ComboGroups> comboGroup, IEnumerable<ComboGroups> defaultMainItems)
		{
			return defaultMainItems.Any()
							? defaultMainItems.Select(x => x.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.FormattedPrice ?? 0).Sum()
							: comboGroup.Count() > 1 && comboGroup.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.Tags is null
							? comboGroup?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.ComboPrices?.Select(y => y.FormattedPrice).FirstOrDefault() ?? 0
							: 0;
		}

		private List<Option> MainItemCouponMealOptions(ComboGroups comboGroups, List<ComboGroups> comboGroupsList, ref int mainItemCount, ref bool mainItemCheckComplete)
		{
			List<Option> options = new List<Option>();
			var optionId = _uniqueNumberGenerator.Next();
			var isDrink = comboGroups.Name.Contains("Drinks") || comboGroups.Name.Contains("Sml Pepsi/Mountain Dew");
			var isSide = comboGroups.Name.Contains("Fries") || comboGroups.Name.Contains("Sides");
			var isMainItem = false;

			var mealOption = new Option
			{
				id = optionId,
				name = comboGroups.Name,
				maximum_select = comboGroups.Count,
				minimum_select = comboGroups.Count,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = !isDrink && !isSide
				? "Choose Item"
				: isDrink
				? "Choose Your Drink"
				: "Choose Your Side"
			};
			
			var defaultPrice = GetCouponDefaultPrice(comboGroups);
			var comboMealItems = isDrink
				? comboGroups.ComboMealItems.Where(item => item.Tags is not null)
				.GroupBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("02")))
					.Select(groupedDrinks => groupedDrinks.OrderBy(drink => drink?.Tags?.FirstOrDefault(tag => tag.StartsWith("03"))?.Split("-")[1]))
					.SelectMany(drinks => drinks).ToList()
				: isSide && !_classic
				? comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboGroups.ComboMealItems;
			foreach (var comboMealItem in comboMealItems)
			{
				var alaCarte = comboGroupsList.Count() == 1;
				var isMainGroup = comboGroupsList.Any(group => group.IsMainGroup && group.ComboMealItems.Any(item => item.MenuRefId == comboMealItem.MenuRefId));
				
				if (isMainGroup && !mainItemCheckComplete)
				{
					isMainItem = CheckMainItem(isMainGroup, ref mainItemCount, ref mainItemCheckComplete, comboMealItems.Count());
				}

				mealOption.items.Add(new Item
				{
					id = _uniqueNumberGenerator.Next(),
					name = comboMealItem?.MenuItemName,
					sku = isDrink ? $"{comboMealItem?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(comboMealItem?.Tags)}"
									: isMainItem
									? $"{comboMealItem?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.MainItemIdentifier}"
									: $"{comboMealItem?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}",
					price = (comboMealItem.Tags is null || !comboMealItem.Tags.Any()) && !isSide 
					|| comboGroups.Name.Contains("Sml Pepsi/Mountain Dew") || comboGroups.Name.Contains("W125AP1")
					? 0 
					: comboMealItem.ComboPrices.Select(x => x.FormattedPrice).FirstOrDefault() - defaultPrice,
					ordering_price = comboMealItem?.ComboPrices?.FirstOrDefault()?.FormattedPrice,
					image_url = comboMealItem.ImageUrl
				});

				if (!isDrink && !isSide)
				{
					var orderedCondimentGroups = comboMealItem.CondimentsGroups.Condiments.Any(x => x.CondimentGroupRefId == 251)
					? comboMealItem.CondimentsGroups.Condiments
					: comboMealItem.CondimentsGroups.Condiments.OrderByDescending(x => x.CondimentGroupRefId);
					
					foreach (var condimentGroup in orderedCondimentGroups)
					{
						mealOption.items?.FirstOrDefault(x => x?.sku?.Split("/")[0] == comboMealItem?.MenuRefId)
							.options.Add(new Kiosk.Menu.Option
							{
								id = _uniqueNumberGenerator.Next(),
								name = condimentGroup.Name,
								maximum_select = condimentGroup.MaximumCount,
								minimum_select = condimentGroup.MinimumCount,
								sku = $"{_uniqueNumberGenerator.Next()}",
								label = condimentGroup.Name,
								items = condimentGroup.CondimentRefItems.OrderBy(item => item?.Tags.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier))).Select(condimentItem => new Item
								{
									id = _uniqueNumberGenerator.Next(),
									name = condimentItem.Name,
									sku = $"{condimentItem.CondimentId} {Constants.MainItemCondimentsIdentifier}",
									image_url = condimentItem.ImageUrl,
									price = condimentItem.Prices?.FirstOrDefault()?.FormattedPrice,
									ordering_price = condimentItem.Prices?.FirstOrDefault()?.FormattedPrice,
									has_multiplier = condimentItem?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
								}).ToList()
							});
					}
				}
			}

			options.Add(mealOption);

			var hasSideCondiments = isSide && comboMealItems.Any(item => item.CondimentsGroups.Condiments.Any(condiment => condiment.CondimentRefItems.Any()));

			if (hasSideCondiments)
			{
				var condimentGroups = comboMealItems.FirstOrDefault()?.CondimentsGroups.Condiments.ToList();

				foreach(var condimentGroup in condimentGroups.OrderBy(group => group.CondimentGroupRefId))
				{
					Kiosk.Menu.Option sideModifierOption = new Kiosk.Menu.Option()
					{

						id = _uniqueNumberGenerator.Next(),
						name = condimentGroup.Name,
						maximum_select = condimentGroup.MaximumCount,
						minimum_select = condimentGroup.MinimumCount,
						sku = _uniqueNumberGenerator.Next().ToString(),
						label = condimentGroup.Name
					};

					foreach (var condiment in condimentGroup.CondimentRefItems)
					{
						sideModifierOption.items.Add(new Item
						{
							id = _uniqueNumberGenerator.Next(),
							name = condiment?.Name,
							sku = $"{condiment.CondimentId} {Constants.SideItemCondimentsIdentifier}",
							_default = false,
							image_url = condiment.ImageUrl,
							price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							ordering_price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							has_multiplier = condiment?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
						});
					}
					options.Add(sideModifierOption);
				}
			}
			
			return options;
		}

		private bool CheckMainItem(bool isMainGroup, ref int mainItemCount, ref bool mainItemCheckComplete, int comboGroupCount)
		{
			if(isMainGroup)
			{
				mainItemCount++;
				
				if(mainItemCount == comboGroupCount)
				{
					mainItemCheckComplete = true;
				}

				return true;
			}

			return false;
		}

		private decimal GetCouponDefaultPrice(ComboGroups comboGroups)
		{
			if (comboGroups.ComboMealItems.Count() == 1)
			{
				return comboGroups.ComboMealItems
					.Select(x => x.ComboPrices.Select(p => p.FormattedPrice).FirstOrDefault())
					.FirstOrDefault();
			}

			if (comboGroups.Name.Contains(TSConstants.Medium) || comboGroups.Name.Contains(TSConstants.JrSmall) || comboGroups.IsAllDrinks)
			{
				return GetFirstPriceFromItems(comboGroups, item => item.Tags is not null && item.IsMediumDefault);
			}

			if (comboGroups.Name.Contains(TSConstants.DrinksLarge))
			{
				return GetFirstPriceFromItems(comboGroups, item => item.Tags is not null && item.IsLargeDefault);
			}

			if (!comboGroups.Name.Contains(TSConstants.DrinksMedium) && !comboGroups.Name.Contains(TSConstants.DrinksLarge))
			{
				return GetFirstPriceFromItems(comboGroups, item => item.Tags is not null && item.Tags.Any(tag => tag.Contains("Default")));
			}

			return 0;
		}

		private decimal GetFirstPriceFromItems(ComboGroups comboGroups, Func<ComboMealItems, bool> predicate)
		{
			return comboGroups.ComboMealItems
				.Where(predicate)
				.SelectMany(item => item.ComboPrices.Select(price => price.FormattedPrice))
				.FirstOrDefault();
		}

		private List<Kiosk.Menu.OptionReference> CreateCouponMealOption(List<ComboGroups> comboGroup, decimal mealPrice, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var mainItemCount = 0;
			var mainItemCheckComplete = false;

			foreach (var item in comboGroup)
			{
				var mainItemOptions = comboGroup is not null ? MainItemCouponMealOptions(item, comboGroup, ref mainItemCount, ref mainItemCheckComplete) : new List<Option>();
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			}

			return optionList;
		}

		private Section CreateAddOnSection(string sectionTitle)
		{
			return new Section
			{
				id = _uniqueNumberGenerator.Next(),
				sku = "No Sku",
				items = new List<Item>(),
				name = $"AddOns For {sectionTitle}",
				availability = new Kiosk.Menu.Availability
				{
					status = "hidden"
				}
			};
		}

		private List<Kiosk.Menu.OptionReference> CreateComboAddOnVariantOption(Meal comboMeal, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var mainItemOptions = comboMeal != null ? MainItemOptions(comboMeal.ALaCarte.CondimentGroups, comboMeal.Sides, comboMeal.Drinks, comboMeal.Name) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			return optionList;
		}

		private List<AddOnReference> CreateComboMealAddOn(List<Meal> comboGroups, Action<Addon> addOptionToMenu, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			var addOnList = new List<AddOnReference>();

			var mainItemAddOns = comboGroups != null ? MainItemComboMealAddOns(comboGroups, mapSkuToVariantId) : new List<Addon>();
			mainItemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<Kiosk.Menu.Addon> MainItemComboMealAddOns(List<Meal> comboMealItems, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			List<Addon> addOns = new List<Addon>();
			var optionId = _uniqueNumberGenerator.Next();

			Kiosk.Menu.Addon addOnGroup = new Kiosk.Menu.Addon()
			{
				id = optionId,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Choose your size",
				price_modifier = "0"
			};

			foreach (var item in comboMealItems)
			{
				if (item is not null)
				{
					var mealId = string.IsNullOrEmpty(item.Id)
						? item.ALaCarte.MenuItemId
						: $"{item.Id} - {item.ALaCarte.MenuItemId}";

					var addOnVariantId = item.Name.Contains(TSConstants.Large)
					? $"{mealId} - L"
					: $"{mealId}";

					if (mapSkuToVariantId.ContainsKey(addOnVariantId))
					{
						var variantId = mapSkuToVariantId[addOnVariantId];
						if (variantId != 0)
						{
							addOnGroup.items.Add(new AddonItem()
							{
								id = _uniqueNumberGenerator.Next(),
								variant_id = variantId,
								sku = item.Name.Contains(TSConstants.Large)
								? $"{mealId}{Constants.OptionsUniqueIdentifier}{optionId} - L"
								: $"{mealId}{Constants.OptionsUniqueIdentifier}{optionId}",
								send_down_extras = true,
								send_down_options = true,
								price = GetVariantPrice(item),
								ordering_price = item.ALaCarte.Prices.FirstOrDefault().FormattedPrice
							});
						}
					}
				}
			}
			addOns.Add(addOnGroup);

			return addOns;
		}

		private List<AddOnReference> CreateDessertShakeAddOn(List<Dessert> shakes, Action<Addon> addOptionToMenu, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			var addOnList = new List<AddOnReference>();

			var mainItemAddOns = shakes != null ? MainDessertShakeAddOns(shakes, mapSkuToVariantId) : new List<Addon>();
			mainItemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<Kiosk.Menu.Addon> MainDessertShakeAddOns(List<Dessert> shakes, Dictionary<string, int> mapSkuToVariantId)
		{
			List<Addon> addOns = new List<Addon>();
			var optionId = _uniqueNumberGenerator.Next();

			Kiosk.Menu.Addon addOnGroup = new Kiosk.Menu.Addon()
			{
				id = optionId,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Select Your Size",
				price_modifier = "0"
			};

			foreach (var shake in shakes.OrderBy(x => x.Tags.FirstOrDefault(tag => tag.StartsWith("03"))))
			{
				if (shake is not null)
				{
					if (mapSkuToVariantId.ContainsKey(shake.MenuItemId))
					{
						var variantId = mapSkuToVariantId[shake.MenuItemId];

						if (variantId != 0)
						{
							addOnGroup.items.Add(new AddonItem()
							{
								name = shake.Name,
								id = _uniqueNumberGenerator.Next(),
								variant_id = variantId,
								sku = $"{shake.MenuItemId}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(shake.Tags)}",
								send_down_extras = true,
								send_down_options = true,
								price = shake.Prices.FirstOrDefault() != null ? shake.Prices?.FirstOrDefault()?.FormattedPrice : default,
								ordering_price = shake?.Prices?.FirstOrDefault()?.FormattedPrice
							});
						}
					}
				}
			}
			addOns.Add(addOnGroup);

			return addOns;
		}

		private List<AddOnReference> CreateBeveragesAddOn(List<Drinks> Drinks, Action<Addon> addOptionToMenu, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			var addOnList = new List<AddOnReference>();

			var mainItemAddOns = Drinks != null ? MainBeveragesAddOns(Drinks, mapSkuToVariantId) : new List<Addon>();
			mainItemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<Kiosk.Menu.Addon> MainBeveragesAddOns(List<Drinks> drinkItems, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			List<Addon> addOns = new List<Addon>();
			var optionId = _uniqueNumberGenerator.Next();

			Kiosk.Menu.Addon addOnGroup = new Kiosk.Menu.Addon()
			{
				id = optionId,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Choose Your Drink",
				price_modifier = "0"
			};

			foreach (var item in drinkItems)
			{
				if (item is not null)
				{
					var variantId = mapSkuToVariantId[item.MenuItemId];
					if (variantId != 0)
					{
						addOnGroup.items.Add(new AddonItem()
						{
							id = _uniqueNumberGenerator.Next(),
							variant_id = variantId,
							sku = $"{item.MenuItemId}-B-{BeverageTypeIdentifier(item.DrinkTags)}",
							send_down_extras = true,
							send_down_options = true,
							price = item.Prices.FirstOrDefault() != null ? item.Prices?.FirstOrDefault()?.FormattedPrice : default,
							ordering_price = item?.Prices?.FirstOrDefault()?.FormattedPrice
						});
					}
				}
			}
			addOns.Add(addOnGroup);

			return addOns;
		}

		private decimal GetVariantPrice(Meal item)
		{
				return item.Sides is null && item.Drinks is null
												? (decimal)item.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice
												: (decimal)item.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice
												+ (decimal)item.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices.FirstOrDefault()?.FormattedPrice
												+ (decimal)item.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices.FirstOrDefault()?.FormattedPrice;
		}

		private List<Kiosk.Menu.OptionReference> CreateAddOnVarientOption(ComboMealItems comboMeal, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var mainItemOptions = comboMeal != null ? MainItemOptions(comboMeal.CondimentsGroups, null, null, comboMeal.MenuItemName) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateFamilyMealOption(List<ComboGroups> comboGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			var comboMainItemCount = 0;
			var comboMainItemCheckComplete = false;

			foreach (var item in comboGroups)
			{
				var mainItemOptions = comboGroups != null ? MainItemFamilyMealOptions(item.ComboMealItems, comboGroups, item.Name, item.Count, ref comboMainItemCount, ref comboMainItemCheckComplete) : new List<Option>();
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
				
			}
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateKidsMealOption(List<ComboGroups> comboGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			foreach (var item in comboGroups)
			{
				var mainItemOptions = !item.IsMainItem ? SideItemKidsMealOptions(item.ComboMealItems, item.Name) : MainItemKidsMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups);
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			}
			return optionList;

		}

		private List<Kiosk.Menu.OptionReference> CreateDessertOptions(Dessert dessert, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();

			var mainItemOptions = MainItemKidsMealOptions(dessert.CondimentsGroups);
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));

			return optionList;

		}

		private List<OptionReference> CreateDessertShakeOptions(List<Dessert> shakes, Action<Option> addOptionToMenu)
		{
			var optionList = new List<OptionReference>();

			var mainItemOptions = CreateShakeOptions(shakes);
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new OptionReference(x)));

			return optionList;
		}

		private List<Kiosk.Menu.Option> CreateShakeOptions(List<Dessert> shakes)
		{
			var options = new List<Option>();

			var option = new Option()
			{
				id = _uniqueNumberGenerator.Next(),
				sku = _uniqueNumberGenerator.Next().ToString(),
				label = "Select Your Size",
				items = shakes.Select(shake => new Item
				{
					id = _uniqueNumberGenerator.Next(),
					name = shake.Name,
					sku = shake.MenuItemId,
					price = shake?.Prices.FirstOrDefault()?.FormattedPrice,
					ordering_price = shake?.Prices.FirstOrDefault()?.FormattedPrice,
					image_url = shake.ImageUrl

				}).ToList()
			};

			options.Add(option);

			return options;

		}

		private List<Kiosk.Menu.OptionReference> CreateKingBoxMealOption(List<ComboGroups> comboGroups, Action<Kiosk.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<Kiosk.Menu.OptionReference>();
			foreach (var item in comboGroups)
			{
				var mainItemOptions = new List<Option>();
				if (item.IsKingBoxMainItem)
				{
					mainItemOptions = MainCondimentItemKingBoxMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups, item.Name);
				}
				else
				{
					mainItemOptions = MainItemKingBoxMealOptions(item.ComboMealItems, item.Name);

				}
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new Kiosk.Menu.OptionReference(x)));
			}

			return optionList;
		}


		private List<Kiosk.Menu.Option> MainItemOptions(CondimentsGroups condimentGroups, List<Sides>? sides, List<Drinks>? drinks, string mealName)
		{
			List<Option> options = new List<Option>();

			var orderedCondimentGroups = condimentGroups.Condiments.Any(x => x.CondimentGroupRefId == 251)
				? condimentGroups.Condiments
				: condimentGroups.Condiments.Any(x => x.CondimentGroupRefId == 203 || x.CondimentGroupRefId == 201 || x.CondimentGroupRefId == 149)
				? condimentGroups.Condiments.OrderBy(x => x.CondimentGroupRefId)
				: condimentGroups.Condiments.OrderByDescending(x => x.CondimentGroupRefId);

			var condiments = orderedCondimentGroups.Select(condiment => new Option
			{
				id = _uniqueNumberGenerator.Next(),
				name = condiment.Name,
				maximum_select = condiment.MaximumCount,
				minimum_select = condiment.MinimumCount,
				sku = condiment.CondimentGroupRefId.ToString(),
				label = condiment.Name,
				items = condiment.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty).Select(condimentItem => new Item
				{
					id = _uniqueNumberGenerator.Next(),
					name = condimentItem.Name,
					sku = $"{condimentItem.CondimentId} {Constants.MainItemCondimentsIdentifier}",
					price = condimentItem.Prices.Any() ? condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice : 0,
					ordering_price = condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice,
					image_url = condimentItem.ImageUrl,
					has_multiplier = condimentItem.Tags is not null ? condimentItem.Tags.Any(tag => tag.Contains(TSConstants.Multiplier)) : false
				}).ToList()
			});

			options.AddRange(condiments);

			var filteredSides = !_classic
				? sides?.Where(side => !side.Name.Contains(TSConstants.Bacon))
				: sides;

			if (sides is not null && sides.Any())
			{
				var sideSectionId = _uniqueNumberGenerator.Next();
				Kiosk.Menu.Option sideOption = new Kiosk.Menu.Option()
				{

					id = sideSectionId,
					name = $"Standard Sides {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = "Choose Your Side"
				};

				var defaultPrice = filteredSides.Any(x => x.IsDefault) ? filteredSides?.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.FormattedPrice : (decimal)0.00;

				foreach (var side in filteredSides)
				{
					sideOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = side?.Name,
						sku = $"{side?.MenuItemId}{Constants.OptionsUniqueIdentifier}{sideSectionId}",
						_default = side.IsDefault,
						image_url = side.ImageUrl,
						price = side.Prices.Any() ? (side.IsDefault ? 0 : (side.Prices?.FirstOrDefault()?.FormattedPrice - defaultPrice)) : 0,
						ordering_price = side?.Prices?.FirstOrDefault()?.FormattedPrice,
					});
				}

				options.Add(sideOption);

				if (filteredSides.Any(side => side.CondimentGroups.Condiments.Any()))
				{
					var sideCondimentGroups = filteredSides.FirstOrDefault()?.CondimentGroups.Condiments.ToList();

					foreach(var condimentGroup in sideCondimentGroups.OrderBy(group => group.CondimentGroupRefId))
					{
						var sideModifierOptionId = _uniqueNumberGenerator.Next();
						Kiosk.Menu.Option sideModifierOption = new Kiosk.Menu.Option()
						{

							id = sideModifierOptionId,
							name = condimentGroup.Name,
							maximum_select = condimentGroup.MaximumCount,
							minimum_select = condimentGroup.MinimumCount,
							sku = _uniqueNumberGenerator.Next().ToString(),
							label = condimentGroup.Name
						};

						foreach (var condiment in condimentGroup.CondimentRefItems)
						{
							sideModifierOption.items.Add(new Item
							{
								id = _uniqueNumberGenerator.Next(),
								name = condiment?.Name,
								sku = $"{condiment.CondimentId} {Constants.SideItemCondimentsIdentifier}",
								_default = false,
								image_url = condiment.ImageUrl,
								price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
								ordering_price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
								has_multiplier = condiment?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
							});
						}
						options.Add(sideModifierOption);
					}
				}
			}

			var drinkSectionId = _uniqueNumberGenerator.Next();
			if (drinks is not null && drinks.Any())
			{

				Kiosk.Menu.Option drinkOption = new Kiosk.Menu.Option()
				{
					id = drinkSectionId,
					name = $"Standard Drinks {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = "Choose Your Drink"
				};
				
				var drinkCategories = drinks.SelectMany(drink => drink.DrinkTags.Where(tag => tag.StartsWith("02"))).OrderBy(x => x.Split("-")[1]).ToList();
				var drinkGroups = drinks.GroupBy(drink =>
						drinkCategories.IndexOf(drinkCategories?.FirstOrDefault(category => drink.DrinkTags.Contains(category))));
				var orderedDrinks = drinkGroups.SelectMany(group => group.OrderBy(drink => drink.DrinkTags.FirstOrDefault(tag => tag.StartsWith("03")).Split("-")[1])).ToList();

				var defaultPrice = orderedDrinks.Any(x => x.IsDefault) ? orderedDrinks.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.FormattedPrice : (decimal)0.00;

				foreach (var drink in orderedDrinks)
				{	
					drinkOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = drink?.Name,
						sku = $"{drink?.MenuItemId}{Constants.OptionsUniqueIdentifier}{drinkSectionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(drink.DrinkTags)}",
						_default = drink.IsDefault,
						image_url = drink.ImageUrl,
						price = drink.Prices.Any() 
						? (drink.IsDefault || drink.DrinkTags.Any(x => x.Contains("Hot Beverages")) || (drink.Prices?.FirstOrDefault()?.FormattedPrice - defaultPrice) < 0
						? 0 
						: (drink.Prices?.FirstOrDefault()?.FormattedPrice - defaultPrice)) 
						: 0,
						ordering_price = drink?.Prices?.FirstOrDefault()?.FormattedPrice
					});
				}

				options.Add(drinkOption);
			}

			return options;
		}

		private List<Kiosk.Menu.Option> MainItemKingBoxMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();
			var optionId = _uniqueNumberGenerator.Next();
			var isDrink = mealName.ToLower().Contains("drink");
			var isSide = mealName.ToLower().Contains("fries");
			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = optionId,
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = isDrink
						? "Choose Your Drink"
						: isSide
						? "Choose Your Side"
						: mealName.ToLower().Contains("wing")
						? "Choose Your Wings"
						: mealName
			};
			
			var lowestDefaultPrice = FindLowestDefaultPrice(comboMealItems);
			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = isDrink ? $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(item.Tags)}"
									: $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}", 
					image_url = item?.ImageUrl,
					price = item.Tags is null && !item.MenuItemName.ToLower().Contains("wings") ? 0 : item?.ComboPrices.FirstOrDefault()?.FormattedPrice - lowestDefaultPrice,
					ordering_price = item?.ComboPrices?.FirstOrDefault()?.FormattedPrice
				});
			}
			options.Add(category);

			var hasSideCondiments = isSide && comboMealItems.Any(item => item.CondimentsGroups.Condiments.Any(condiment => condiment.CondimentRefItems.Any()));

			if (hasSideCondiments)
			{
				var condimentGroups = comboMealItems.FirstOrDefault()?.CondimentsGroups.Condiments.ToList();

				foreach(var condimentGroup in condimentGroups.OrderBy(group => group.CondimentGroupRefId))
				{
					Kiosk.Menu.Option sideModifierOption = new Kiosk.Menu.Option()
					{

						id = _uniqueNumberGenerator.Next(),
						name = condimentGroup.Name,
						maximum_select = condimentGroup.MaximumCount,
						minimum_select = condimentGroup.MinimumCount,
						sku = _uniqueNumberGenerator.Next().ToString(),
						label = condimentGroup.Name
					};

					foreach (var condiment in condimentGroup.CondimentRefItems)
					{
						sideModifierOption.items.Add(new Item
						{
							id = _uniqueNumberGenerator.Next(),
							name = condiment?.Name,
							sku = $"{condiment.CondimentId} {Constants.SideItemCondimentsIdentifier}",
							_default = false,
							image_url = condiment.ImageUrl,
							price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							ordering_price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							has_multiplier = condiment?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
						});
					}
					options.Add(sideModifierOption);
				}	
			}

			return options;
		}

		private List<Kiosk.Menu.Option> MainCondimentItemKingBoxMealOptions(CondimentsGroups condimentsGroups, string mealName)
		{
			List<Option> options = new List<Option>();
			foreach (var condiments in condimentsGroups.Condiments)
			{
				if (string.IsNullOrEmpty(condiments.Name))
				{
					continue;
				}
				Kiosk.Menu.Option category = new Kiosk.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.CondimentRefItems.Count(),
					minimum_select = 0,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems.OrderBy(item => item?.Tags.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier))))
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier}",
							price = condimentItem.Prices.Any() ? condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice : 0,
							ordering_price = condimentItem?.Prices.FirstOrDefault()?.FormattedPrice,
							image_url = condimentItem.ImageUrl,
							has_multiplier = condimentItem?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
						});

					}
				}
				options.Add(category);
			}

			return options;
		}

		private List<Kiosk.Menu.Option> SideItemKidsMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();
			var isDrink = mealName.ToLower().Contains("drink");
			var optionId = _uniqueNumberGenerator.Next();

			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = (!isDrink) ? "Choose Your Side" : "Choose Your Drink",
			};

			var defaultPrice = comboMealItems.Any(x => x.Tags is not null && x.Tags.Any(x => x.Contains("Default"))) ? comboMealItems.Where(x => x.Tags.Any(x => x.Contains("Default"))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.FormattedPrice : (decimal)0.00;

			foreach (var item in comboMealItems)
			{
				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = isDrink ? $"{item?.MenuRefId.ToString()}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(item.Tags)}"
									: $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}",
					_default = item.Tags is not null ? item.Tags.Any(x => x.Contains("Default")) : false,
					price = item.Tags is null || !item.Tags.Any(x => x.Contains("Default")) ? item?.ComboPrices?.FirstOrDefault()?.FormattedPrice - defaultPrice : 0,
					ordering_price = item?.ComboPrices?.FirstOrDefault()?.FormattedPrice,
					image_url = item.ImageUrl,
				});
			}
			options.Add(category);

			var hasSideCondiments = !isDrink && comboMealItems.Any(item => item.CondimentsGroups.Condiments.Any(condiment => condiment.CondimentRefItems.Any()));

			if (hasSideCondiments)
			{
				var condimentGroups = comboMealItems.FirstOrDefault()?.CondimentsGroups.Condiments.ToList();

				foreach(var condimentGroup in condimentGroups.OrderBy(group => group.CondimentGroupRefId))
				{
					Kiosk.Menu.Option sideModifierOption = new Kiosk.Menu.Option()
					{

						id = _uniqueNumberGenerator.Next(),
						name = condimentGroup.Name,
						maximum_select = condimentGroup.MaximumCount,
						minimum_select = condimentGroup.MinimumCount,
						sku = _uniqueNumberGenerator.Next().ToString(),
						label = condimentGroup.Name
					};

					foreach (var condiment in condimentGroup.CondimentRefItems)
					{
						sideModifierOption.items.Add(new Item
						{
							id = _uniqueNumberGenerator.Next(),
							name = condiment?.Name,
							sku = $"{condiment.CondimentId} {Constants.SideItemCondimentsIdentifier}",
							_default = false,
							image_url = condiment.ImageUrl,
							price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							ordering_price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							has_multiplier = condiment?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
						});
					}
					options.Add(sideModifierOption);
				}
			}

			return options;
		}
		private List<Kiosk.Menu.Option> MainItemKidsMealOptions(CondimentsGroups condimentsGroups)
		{
			List<Option> options = new List<Option>();
			var orderedCondiments = condimentsGroups.Condiments.Any(condiment => condiment.CondimentGroupRefId == 201)
				? condimentsGroups.Condiments.OrderBy(condiment => condiment.CondimentGroupRefId)
				: condimentsGroups.Condiments;

			foreach (var condiments in orderedCondiments)
			{
				Kiosk.Menu.Option category = new Kiosk.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				foreach (var condimentItem in condiments.CondimentRefItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier}",
							price = condimentItem.Prices.Any() ? condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice : 0,
							ordering_price = condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice,
							image_url = condimentItem.ImageUrl,
							has_multiplier = condimentItem?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
						});
					}

				}
				options.Add(category);

			}
			return options;
		}

		private List<Kiosk.Menu.Option> MainItemFamilyMealOptions(IEnumerable<ComboMealItems> comboMealItems, List<ComboGroups> comboGroupsList, string mealName, int count, ref int comboMainItemCount, ref bool comboMainItemCheckComplete)
		{
			List<Option> options = new List<Option>();
			var optionId = _uniqueNumberGenerator.Next();
			var isDrink = mealName.ToLower().Contains("drink");
			var isSide = mealName.ToLower().Contains("sides") || mealName.ToLower().Contains(TSConstants.FriesSmall.ToLower());
			var isNuggets = mealName.ToLower().Contains("nuggets");
			var isMainItem = false;
			
			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = optionId,
				name = mealName,
				maximum_select = count,
				minimum_select = count,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = isNuggets
				? "Choose Your Nuggets"
				: !isDrink && !isSide
				? "Choose Your Burger"
				: isDrink
				? "Choose Your Drink"
				: "Choose Your Side"
			};

			var lowestDefaultPrice = FindLowestDefaultPrice(comboMealItems);

			comboMealItems = isDrink
				? comboMealItems.Count() > 2 ?
				comboMealItems.Where(item => item.Tags is not null)
					.GroupBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("02")))
					.Select(groupedDrinks => groupedDrinks.OrderBy(drink => drink?.Tags?.FirstOrDefault(tag => tag.StartsWith("03"))?.Split("-")[1]))
					.SelectMany(drinks => drinks).ToList() : comboMealItems
				: isSide && !_classic
				? comboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboMealItems;
			
			foreach (var item in comboMealItems)
			{
				var isMainGroup = comboGroupsList.Any(group => group.IsMainGroup && group.ComboMealItems.Any(item => item.MenuRefId == item.MenuRefId));

				if (isMainGroup && !comboMainItemCheckComplete)
				{
					isMainItem = CheckMainItem(isMainGroup, ref comboMainItemCount, ref comboMainItemCheckComplete, comboMealItems.Count());
				}

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = isDrink 
					? $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(item?.Tags)}"
					: isMainItem
					? $"{item?.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.MainItemIdentifier}"
					: $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}",
					price = (item.Tags is null || !item.Tags.Any()) && !isSide ? 0 : item?.ComboPrices.FirstOrDefault()?.FormattedPrice - lowestDefaultPrice,
					ordering_price = item?.ComboPrices.FirstOrDefault()?.FormattedPrice,
					image_url = item.ImageUrl,
				});

				if (!isDrink && !isSide)
				{
					var orderedCondiments = isNuggets
						? item.CondimentsGroups.Condiments.OrderBy(condiment => condiment.CondimentGroupRefId)
						: item.CondimentsGroups.Condiments;
					
					foreach (var condimentGroup in orderedCondiments)
					{
						category.items?.FirstOrDefault(x => x?.sku?.Split("/")[0] == item?.MenuRefId)
							.options.Add(new Kiosk.Menu.Option
							{
								id = _uniqueNumberGenerator.Next(),
								name = condimentGroup.Name,
								maximum_select = condimentGroup.MaximumCount,
								minimum_select = condimentGroup.MinimumCount,
								sku = $"{_uniqueNumberGenerator.Next()}",
								label = condimentGroup.Name,
								items = condimentGroup.CondimentRefItems.OrderBy(item => item?.Tags.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier))).Select(condimentItem => new Item
								{
									id = _uniqueNumberGenerator.Next(),
									name = condimentItem.Name,
									sku = $"{condimentItem.CondimentId} {Constants.MainItemCondimentsIdentifier}",
									image_url = condimentItem.ImageUrl,
									price = condimentItem.Prices?.FirstOrDefault()?.FormattedPrice,
									ordering_price = condimentItem.Prices?.FirstOrDefault()?.FormattedPrice,
									has_multiplier = condimentItem?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
								}).ToList()
							});
					}
				}
			}

			options.Add(category);

			var hasSideCondiments = isSide && comboMealItems.Any(item => item.CondimentsGroups.Condiments.Any(condiment => condiment.CondimentRefItems.Any()));

			if (hasSideCondiments)
			{
				foreach(var condimentGroup in comboMealItems?.FirstOrDefault()?.CondimentsGroups.Condiments.OrderBy(group => group.CondimentGroupRefId))
				{
					Kiosk.Menu.Option sideModifierOption = new Kiosk.Menu.Option()
					{

						id = _uniqueNumberGenerator.Next(),
						name = condimentGroup.Name,
						maximum_select = condimentGroup.MaximumCount,
						minimum_select = condimentGroup.MinimumCount,
						sku = _uniqueNumberGenerator.Next().ToString(),
						label = condimentGroup.Name
					};

					foreach (var condiment in condimentGroup.CondimentRefItems)
					{
						sideModifierOption.items.Add(new Item
						{
							id = _uniqueNumberGenerator.Next(),
							name = condiment?.Name,
							sku = $"{condiment.CondimentId} {Constants.SideItemCondimentsIdentifier}",
							_default = false,
							image_url = condiment.ImageUrl,
							price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							ordering_price = condiment?.Prices?.FirstOrDefault()?.FormattedPrice,
							has_multiplier = condiment?.Tags?.Any(tag => tag.Contains(TSConstants.Multiplier)) ?? false
						});
					}

					options.Add(sideModifierOption);
				}
				
			}
			
			return options;
		}

		private List<AddOnReference> CreateFamilyMealAddOn(List<ComboGroups> comboGroups, Action<Addon> addOptionToMenu)
		{
			var addOnList = new List<AddOnReference>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			foreach (var item in comboGroups)
			{
				var mainItemAddOns = comboGroups != null ? MainItemFamilyMealAddOns(item, ref mainItemCheckComplete, ref mainItemCount) : new List<Addon>();
				mainItemAddOns.ForEach(option => addOptionToMenu(option));
				addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));
			}
			return addOnList;

		}

		//private List<AddOnReference> CreateFamilyMealAddOn1(List<ComboGroups> comboGroups, Action<Addon> addOptionToMenu, Dictionary<string, int> mapSkuToVariantId = default!)
		//{
		//	var addOnList = new List<AddOnReference>();
		//	foreach (var item in comboGroups)
		//	{
		//		var mainItemAddOns = comboGroups != null ? MainItemFamilyMealAddOns(item.ComboMealItems, item.Name, mapSkuToVariantId) : new List<Addon>();
		//		mainItemAddOns.ForEach(option => addOptionToMenu(option));
		//		addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));
		//	}
		//	return addOnList;

		//}

		private List<Kiosk.Menu.Addon> MainItemFamilyMealAddOns(ComboGroups comboGroups,
			ref bool mainItemCheckComplete, ref int mainItemCount)
		{
			List<Addon> addons = new List<Addon>();

			Kiosk.Menu.Addon addon = new Kiosk.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = comboGroups.Name,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = comboGroups.Name.Contains("Nuggets")
				? "Nuggets"
				: comboGroups.Name.Contains(TSConstants.FriesSmall)
				? $"Choose your Fries"
				: $"Choose your {comboGroups.Name}",
				price_modifier = "0"
			};


			foreach (var item in comboGroups.ComboMealItems.Where(x => !string.IsNullOrEmpty(x.MenuItemName)))
			{
				if (item.ComboPrices is not null)
				{
					var defaultPrice = comboGroups.ComboMealItems.Where(x => !string.IsNullOrEmpty(x.MenuItemName))
						.FirstOrDefault(x => x.IsDefault || comboGroups.IsTwoForDeal).ComboPrices.FirstOrDefault().Price;
					addon.items.Add(new Kiosk.Menu.AddonItem()
					{
						id = _uniqueNumberGenerator.Next(),
						variant_id = 0,
						sku = IsMainItem(ref mainItemCheckComplete, ref mainItemCount, comboGroups) &&
						(!comboGroups.Name.Contains(TSConstants.Fries) || !comboGroups.Name.Contains(TSConstants.Sides))
						? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices?.FirstOrDefault()?.Price}"
						: $"{item.MenuRefId} : {item.ComboPrices?.FirstOrDefault()?.Price}",
						send_down_extras = true,
						send_down_options = true,
						price = comboGroups.Name.Contains(TSConstants.Sides) || comboGroups.Name.Contains(TSConstants.Fries)
						? (decimal)Math.Round(item.ComboPrices.FirstOrDefault().Price - defaultPrice, 2)
						: (decimal)0.00

					});
				}
			}
			addons.Add(addon);

			return addons;
		}

		private bool IsMainItem(ref bool mainItemCheckComplete, ref int mainItemCount, ComboGroups comboGroups)
		{
			if (mainItemCheckComplete)
				return false;

			if (comboGroups.IsMainGroup)
			{
				mainItemCount++;

				if (mainItemCount == comboGroups.ComboMealItems.Count())
				{
					mainItemCheckComplete = true;
				}
				return true;
			}

			return false;
		}

		private List<Kiosk.Menu.Addon> MainItemFamilyMealAddOns1(IEnumerable<ComboMealItems> comboMealItems, string mealName, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			List<Addon> addOns = new List<Addon>();
			var optionId = _uniqueNumberGenerator.Next();

			Kiosk.Menu.Addon addOnGroup = new Kiosk.Menu.Addon()
			{
				id = optionId,
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = mealName.Contains("Nuggets") ? "Nuggets" : $"Choose your burger - {mealName}",
				price_modifier = "0"
			};

			foreach (var item in comboMealItems)
			{
				if (mapSkuToVariantId.ContainsKey(item.MenuRefId))
				{
					var variantId = mapSkuToVariantId[item.MenuRefId];
					if (variantId != 0)
					{
						if (item.ComboPrices is not null)
						{
							addOnGroup.items.Add(new AddonItem()
							{
								id = _uniqueNumberGenerator.Next(),
								variant_id = variantId,
								sku = $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}",
								send_down_extras = true,
								send_down_options = true,
								price = 0
							});
						}
					}
				}
			}
			addOns.Add(addOnGroup);

			return addOns;
		}

		public decimal AlternativeMainItemPricing(List<ComboGroups> meal)
		{
			var total = (decimal)0.00;
			try
			{
				meal.ForEach(x =>
				{
					if (x.IsMainItem)
					{
						total += (decimal)x.ComboMealItems.FirstOrDefault().ComboPrices?.FirstOrDefault()?.FormattedPrice;
					}
					else
					{
						total += (decimal)x.ComboMealItems.Where(x => x.Tags is not null
						&& x.Tags.Any(x => x.Contains("Default")))
						.Select(x => x.ComboPrices?.FirstOrDefault()).FirstOrDefault()?.FormattedPrice;
					}
				});
			}
			catch(Exception ex)
			{

			}

			return total;
		}

		public decimal MainFamilyMealItemPricing(List<ComboGroups> mealGroups)
		{
			var totalFamilyMeal = 0.00m;
			
			foreach (var group in mealGroups)
			{
				if(group.Name != "Sides" && group.Name != "Drinks" && !group.Name.Contains("Fries"))
				{
					if(group.Name == "King Whopper Jr")
					{
						totalFamilyMeal += group.ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().FormattedPrice;
					}
					else
					{
						totalFamilyMeal += group.ComboMealItems.Where(item => item.IsDefaultKingSizeComboItems)
						.SelectMany(item => item.ComboPrices).Sum(combo => combo.FormattedPrice) * group.Count;
					}
				}
				else
				{
					totalFamilyMeal += group.ComboMealItems.FirstOrDefault(item => item.IsMediumDefault).ComboPrices
					.FirstOrDefault().FormattedPrice * group.Count;
				}
				
			}

			return totalFamilyMeal;
		}

		public decimal MainAddOnItemPricing(ComboMealItems meal)
		{
			var total = meal.ComboPrices.Select(x => x.FormattedPrice).Sum();

			return total;
		}

		private void AddMenuSection(Section menuSection)
		{
			menuSection.image_url = menuSection.items.FirstOrDefault().image_url;
			if (menuSection.items.Any())
			{
				_kioskMenu.sections.Add(menuSection);
				_kioskMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}
		}

		public decimal FindLowestDefaultPrice(IEnumerable<ComboMealItems> comboMealItems)
		{
			return comboMealItems.Where(x => x.Tags is not null && x.Tags.Any(tag => tag.StartsWith("Default")))
				.Select(x => x.ComboPrices.FirstOrDefault().FormattedPrice)
				.FirstOrDefault();
		}

		private string BeverageTypeIdentifier(List<string> drinkTags)
		{
			if (drinkTags is not null)
			{
				var secondTag = drinkTags.OrderBy(x => x).Where(x => x.StartsWith("02")).FirstOrDefault();
				var strippedTag = secondTag is not null ? Regex.Replace(secondTag, @"[\d-]", "") : string.Empty;
				return strippedTag switch
				{
					Constants.HotBeverage or
						Constants.EspressoBeverage => "H",
					Constants.ColdBeverage => "C",
					Constants.ShakeBeverage => "S",
					_ => ""
				};
			}
			return string.Empty;
		}

	}
}
