using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.RegularExpressions;
using AngleSharp.Common;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MrD;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.TransactionServices;
using PoS.TransactionServices.DTO;
using TransactionServices;
using Utilities.Models;
using Utilities.Services;
using static Utilities.Enums;
using Addon = MrD.Menu.Addon;
using AddonItem = MrD.Menu.AddonItem;
using AddOnReference = MrD.Menu.AddOnReference;
using Availability = MrD.Menu.Availability;
using Item = MrD.Menu.Item;
using Option = MrD.Menu.Option;
using Section = MrD.Menu.Section;

namespace Utilities
{
	public class TransactionServicesMrDMenuGenerator : TSMenuBase
	{
		private readonly MrDRSSPService _mrdService;
		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly ITokenService _tokenService;
		private readonly IBlobClientService _blobService;
		private readonly ITSAuthenticationService _tsAuthenticationService;
		private readonly ITSMenuBuilder _menuBuilder;
		private readonly IMenuGeneratorBuilder _menuGeneratorBuilder;
		private readonly TSSignInService _signInService;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private bool _noShakes;
		private bool _halaal;

		private MrDMenu _mrdMenu = new MrDMenu();


		public TransactionServicesMrDMenuGenerator(ILogger<TransactionServicesMrDMenuGenerator> logger, TransactionService transactionService, MrDRSSPService mrdService, IOptions<MenuGenerationSettings> menuGenerationSettings, 
			ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService, ITSAuthenticationService tsAuthenticationService,
			ITSMenuBuilder menuBuilder, IMenuGeneratorBuilder menuGeneratorBuilder) : base(logger, transactionService, menuBuilder, menuGeneratorBuilder)
		{
			_mrdService = mrdService;
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_tokenService = tokenService;
			_blobService = blobClientService;
			_signInService = signInService;
			_tsAuthenticationService = tsAuthenticationService;
			_menuBuilder = menuBuilder;
			_menuGeneratorBuilder = menuGeneratorBuilder;
		}

		public async Task MenuGenerator()
		{
			var menuResponseList = new List<MenuResponseModel>();
			var cachedMenus = new ConcurrentDictionary<string, Result<ITSMenuBuilder>>();
			var tasks = new List<Task>();

			foreach(var detail in _menuGenerationSettings.MrD.TSMenuDetail)
			{
				await ProcessMenuDetail(cachedMenus, detail, menuResponseList);
			}

			_logger.LogInformation(JsonConvert.SerializeObject(menuResponseList));
			
		}

		public async Task ProcessMenuDetail(ConcurrentDictionary<string, Result<ITSMenuBuilder>> cachedMenus, TSMenuDetail detail, List<MenuResponseModel> menuResponseList)
		{
			if (!cachedMenus.ContainsKey(detail.StoreId))
			{
				var tsMenu = await GetMenuAsync(detail.StoreId, TSConstants.MrDRevenueCentre);

				cachedMenus.TryAdd(detail.StoreId, tsMenu);
			}

			_mrdMenu = new MrDMenu();
			IsHalaalMenu(detail.MenuType);
			_noShakes = IncludeShakes(detail.MenuType);
			var customBuiltMenu = BuildMenuAsync(cachedMenus[detail.StoreId], TSConstants.UberEatsRevenueCentre);

			var menu = PopulateMrDMenu(customBuiltMenu, detail.MenuType);
			await UploadMenu(menu, menuResponseList);
		}

		private async Task<List<MenuResponseModel>> UploadMenu(MrDMenu menu, List<MenuResponseModel> menuResponseList)
		{
			var menujson = JsonConvert.SerializeObject(menu);
			var menuResult = await _mrdService.UploadMenu(menu).ConfigureAwait(false);
			if (!menuResult.IsSuccess)
			{
				menuResponseList.Add(new MenuResponseModel
				{
					MenuType = menu.menu_type,
					Error = menuResult.Error
				});
			}
			else
			{
				menuResponseList.Add(new MenuResponseModel
				{
					MenuType = menu.menu_type,
					MenuId = menuResult.Value.ToString()
				});
				_logger.LogInformation($"MrD Menu type: {menu.menu_type} id:{menuResult.Value} NoShakes:{_noShakes} uploaded");
			}
			var jsonMenuResponse = JsonConvert.SerializeObject(menuResponseList);
			return menuResponseList;
		}

		private MrDMenu PopulateMrDMenu(TSMenu tsMenu, string menuType)
		{

			_mrdMenu.name = $"{MenuName} - {menuType}";
			_mrdMenu.menu_type = menuType;

			var featuredItems = new Dictionary<int, string>();
			bool addonSectionCreated = false;
			var variantIdDictionary = new Dictionary<string, int>();
			var addons = new List<AddOnReference>();
			var unconventionalAddons = new List<AddOnReference>();

			tsMenu = _menuGeneratorBuilder
				.InjectPopulatedMenu(tsMenu)
				.ConfigureShakes(_noShakes)
				.ConfigureEspressoBeverages(TSConstants.MrDRevenueCentre)
				.BuildMenu();

			foreach (var section in tsMenu.Sections.OrderBy(x => x.Title).Where(x => !TSConstants.ExcludedSections.Any(y => x.Title.Contains(y))))
			{
				var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };
				var addonSections = new List<Section>();
				bool unconventionalAddonsCreated = false;

				var sectionMeals = _menuGeneratorBuilder.GetSectionItems(section)
				.FormatSectionItems(section)
				.BuildItems();

				foreach(var meal in sectionMeals.Where(x => !string.IsNullOrEmpty(x.Key)))
				{
					var comboMeals = meal.OfType<ComboMeals>().ToList();
					var drinks = meal.OfType<Drinks>().ToList();
					
					unconventionalAddonsCreated = (section.StrippedTitle == MenuSections.FamilyMeals.Humanize() 
						|| section.StrippedTitle == MenuSections.Favourites.Humanize()) ? false : unconventionalAddonsCreated;
					unconventionalAddons = (section.StrippedTitle == MenuSections.FamilyMeals.Humanize()
						|| section.StrippedTitle == MenuSections.Favourites.Humanize()) ? new List<AddOnReference>() : unconventionalAddons;
					UnconventionalMeal = comboMeals?.FirstOrDefault()?.UnconventionalMeals.Any() ?? false;

					if (comboMeals.Any() || drinks.Any())
					{
					
							if (!addonSectionCreated)
							{
								addons = PopulateAddons(ref addonSectionCreated, addons, comboMeals?.FirstOrDefault());
								var addonSection = GenerateAddonSection(ref addonSectionCreated, variantIdDictionary, comboMeals?.FirstOrDefault(), section.StrippedTitle);
								addonSections.Add(addonSection);
							}
								
							if (!unconventionalAddonsCreated && UnconventionalMeal)
							{
								unconventionalAddons = PopulateAddons(unconventionalAddons, comboMeals.FirstOrDefault()?.UnconventionalMeals.ToList(), section.StrippedTitle);
								var addonSection = GenerateAddonSection(comboMeals.FirstOrDefault()?.UnconventionalMeals.ToList(), section.StrippedTitle, ref unconventionalAddonsCreated, variantIdDictionary);
								addonSections.Add(addonSection);
							}

						GenerateMenuSectionItems(menuSection, featuredItems, addons,unconventionalAddons, comboMeals, meal.Key, drinks);
					}
				}
				AddMenuSection(menuSection);
				addonSections.ForEach(section =>
				{
					if (section.items.Any())
					{
						_mrdMenu.sections.Add(section);
						_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
					}
				});
			}

			foreach (var option in _mrdMenu.options)
			{
				if (!option.items.Any())
				{
					Console.WriteLine($"Option: {option} item is empty");
				}
			}

			//SetDisplay Order
			_mrdMenu.sections.ForEach(x => x.orderindex = TSConstants.MrDDisplayOrder.FirstOrDefault(y => y.Value == x.name).Key);
			_mrdMenu.sections = _mrdMenu.sections.OrderBy(x => x.orderindex).ToList();

			return _mrdMenu;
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

		private List<AddOnReference> PopulateAddons(ref bool addonSectionCreated, List<AddOnReference> addons, ComboMeals comboMeals)
		{
			if (!addonSectionCreated)
			{
				var variants = PopulateVariants(comboMeals);
				addons.AddRange(variants
					.Where(variant => variant.Sides is not null && variant.Sides.Any())
					.SelectMany(variant => CreateStandardMealAddon(variant.Sides, m => _mrdMenu.addons.Add(m), variant.Name))
					.ToList());
			}

			return addons;
		}

		private List<AddOnReference> PopulateAddons(List<AddOnReference> addons, List<ComboGroups> comboGroups, string section)
		{
			var options = GetOptions(comboGroups, section);
			var addonItems = GetAddons(comboGroups, options);

			addons.AddRange(CreateFamilyMealAddOn(addonItems, addon => _mrdMenu.addons.Add(addon)));

			return addons;
		}

		private List<MrD.Menu.Variant> PopulateBeverages(List<Drinks> beverages, string beverageName)
		{
			var variants = new List<MrD.Menu.Variant>();

			foreach (var drink in beverages)
			{
				variants.Add(new MrD.Menu.Variant
				{
					name = !drink.Name.Contains(beverageName) ? $"{beverageName} {drink.Name}" : $"{drink.Name}",
					id = _uniqueNumberGenerator.Next(),
					price = drink.Prices.Any() ? (float)drink.Prices.FirstOrDefault()?.Price : (float)0.00,
					sku = $"{drink.MenuItemId} : {drink.Prices.FirstOrDefault()?.Price}",
				});
			}

			return variants;
		}

		private Section GenerateAddonSection(ref bool addonSectionCreated, Dictionary<string, int> variantIdDictionary, ComboMeals meal, string section)
		{
			var variants = PopulateVariants(meal);
				var addonSection = new Section
				{
					id = _uniqueNumberGenerator.Next(),
					sku = "No Sku",
					name = $"Addons for Sides",
					availability = new Availability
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
								variants = new List<MrD.Menu.Variant>
										{
												new MrD.Menu.Variant
												{
													name = side.Name,
													id = variantID,
													price = (int)Math.Truncate(side.Prices.FirstOrDefault().Price - defaultPrice),
													sku = side?.MenuItemId,
													options = CreateSideAddOnVariantOption(side.CondimentGroups, (m) => _mrdMenu.options.Add(m)),
													visible = false
												}
										}
							};
						})));

			addonSectionCreated = true;

			_mrdMenu.addons.ForEach(x =>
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
				availability = new Availability
				{
					status = "hidden"
				}
			};

			foreach(var addon in addons)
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
						return new MrD.Menu.Variant
						{
							name = x.MenuItemName,
							id = variantID,
							price = (float)Math.Round(MainAddOnItemPricing(x) - (double)defaultPrice, 2),
							sku = x?.MenuRefId.ToString(),
							options = CreateAddOnVarientOption(x, (m) => _mrdMenu.options.Add(m)),
							visible = true
						};
					}).ToList()
				});
			}

			unconventionalAddonsCreated = true;

			_mrdMenu.addons.Where(addon => !addon.name.Contains(TSConstants.Medium) && !addon.name.Contains(TSConstants.Large))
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

		private void GenerateMenuSectionItems(Section menuSection, Dictionary<int, string> featuredItems, List<AddOnReference> addons, List<AddOnReference> unconventionalAddons,
			List<ComboMeals> comboMeals, string mainItemName,
			List<Drinks> drinks)
		{
			var id = _uniqueNumberGenerator.Next();
			var isSideAndDip = menuSection.name == MenuSections.SidesAndDips.Humanize();
			FeaturedItemCheck(mainItemName, id, featuredItems);
			var image = GetMainItemImage(drinks.FirstOrDefault(), comboMeals?.FirstOrDefault()?.UnconventionalMeals.FirstOrDefault(), comboMeals?.FirstOrDefault()?.ALaCarte.ALaCarte, null);
			var description = GetMainItemDescription(drinks.FirstOrDefault(), comboMeals?.FirstOrDefault()?.UnconventionalMeals.FirstOrDefault(), comboMeals?.FirstOrDefault()?.ALaCarte.ALaCarte, null);
			var mealVariants = PopulateVariants(comboMeals.FirstOrDefault());
			var variants = drinks.Any() 
				? PopulateBeverages(drinks, mainItemName)
				: !isSideAndDip
				? PopulateVariants(mealVariants, menuSection.name, comboMeals?.FirstOrDefault(), drinks, addons, unconventionalAddons)
				: PopulateVariants(comboMeals, addons);

			menuSection.items.Add(new Item
			{
				name = mainItemName,
				id = id,
				sku = _uniqueNumberGenerator.Next().ToString(),
				image_url = image,
				visible = true,
				description = description,
				variants = variants
			});
		}

		private List<MrD.Menu.Variant> PopulateMealVariants(List<Meal> mealVariants, List<Drinks> drinks, List<AddOnReference> addons)
		{
			var variants = new List<MrD.Menu.Variant>();
	
			foreach (var meal in mealVariants.Where(variant => variant.ALaCarte is not null))
			{
				var variant = new MrD.Menu.Variant
				{
					name = meal.Name == meal.ALaCarte.Name ? meal.ALaCarte.Name : $"{meal.ALaCarte.Name} {meal.Name}",
					id = _uniqueNumberGenerator.Next(),
					price = (float)MainItemPricing(meal),
					sku = meal.Name == TSConstants.Only || string.IsNullOrEmpty(meal.Id) 
					? $"{meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault()?.Price}"
					: $"{meal.Id} - {meal.ALaCarte.MenuItemId} : {meal.ALaCarte.Prices.FirstOrDefault()?.Price}",
					options = CreateVarientOption(meal, (m) => _mrdMenu.options.Add(m)),
					addons = meal.Sides is not null ? addons.Where(addon => addon.name.Contains(meal.Name.Replace("Meal", ""))).ToList() : new List<AddOnReference>()
				};

				variants.Add(variant);
			}

			return variants;
		}

		private List<MrD.Menu.Variant> PopulateUnconventionalMeals(ComboMeals comboMeal, string section, List<AddOnReference> addons)
		{
			var variants = new List<MrD.Menu.Variant>();
			var options = GetOptions(comboMeal.ComboGroups.ToList(), section);
			var sku = section == MenuSections.KidsJuniorMeals.Humanize()
				? $"{comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealId} - {comboMeal.UnconventionalMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.MenuRefId} " +
							$": {comboMeal.UnconventionalMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price}"
				: section == MenuSections.KingValueMeals.Humanize() && comboMeal.UnconventionalMeals.Count <= 2
				? $"{comboMeal.UnconventionalMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.MenuRefId} " +
								$": {comboMeal.UnconventionalMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.AlaCarteItemPrices.FirstOrDefault()?.Price}"
				: section == MenuSections.KingValueMeals.Humanize()
				? $"{comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealId} - {comboMeal.UnconventionalMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.MenuRefId} " +
							$": {comboMeal.UnconventionalMeals?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price}"
				: comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealId;

			var variant = new MrD.Menu.Variant
			{
				name = comboMeal.Name,
				id = _uniqueNumberGenerator.Next(),
				price = (float)MainFamilyMealItemPricing(comboMeal.ComboGroups.ToList(), section),
				sku = sku,
				options = section == MenuSections.FamilyMeals.Humanize()
				? CreateFamilyMealOption(options, (m) => _mrdMenu.options.Add(m))
				: CreateKingBoxMealOption(options, (m) => _mrdMenu.options.Add(m)),
				addons = section != MenuSections.KingValueMeals.Humanize()
				? addons
					.Where(addon => comboMeal.ComboGroups?.Any(group => group.Name == addon.name) == true)
					.ToList()
				: addons
				.Where(addon => comboMeal.ComboGroups?.Any(group => group.Name == addon.name) == true)
				.TakeLast(1)
				.ToList(),
				visible = true
			};

			variants.Add(variant);
			

			return variants;
		}

		private static List<ComboGroups> GetAddons(List<ComboGroups> comboGroups, List<ComboGroups> options)
		{
			return comboGroups.Except(options).ToList();
		}

		private static List<ComboGroups> GetOptions(List<ComboGroups> comboGroups, string section)
		{
			var combos = section.DehumanizeTo<MenuSections>() switch
			{
				MenuSections.FamilyMeals => comboGroups.Where(item => item.Name.Contains(TSConstants.KingDrink) || item.Name.Contains(TSConstants.Drinks)).ToList(),
				MenuSections.KidsJuniorMeals => comboGroups.Where(item => !item.Name.Contains(TSConstants.Sides)).ToList(),
				MenuSections.KingValueMeals => comboGroups.Where(item => !item.Name.Contains(TSConstants.FriesSmall)).ToList(),
				MenuSections.Favourites => comboGroups.Where(item => item.Name.Contains(TSConstants.Drinks)).ToList(),
				_ => new List<ComboGroups>()
			};

			return combos;
		}

		private void FeaturedItemCheck(string itemName, int id, Dictionary<int, string> featuredItems)
		{
		
			if (_menuGenerationSettings.MrD.FeaturedItems.Any(item => item == itemName.Replace("Meal", "").Trim()))
			{
				featuredItems.Add(id, itemName.Replace("Meal", "").Trim());
				
				_mrdMenu.featured_items = new Featured_Items[]
				{
					new Featured_Items
					{
						type = "featured_item",
						items = featuredItems
							.OrderBy(item =>
								{
									var index = _menuGenerationSettings.MrD.FeaturedItems.IndexOf(item.Value);
									return index == -1 ? int.MaxValue : index;
								})
							.Select(x => x.Key)
							.ToList()
					}
				};
			}
		}

        private List<MrD.Menu.Variant> PopulateVariants(List<Meal> meals, string section, ComboMeals unconventionalMeals, List<Drinks> drinks, List<AddOnReference> addons, 
			List<AddOnReference> unconventionalAddons)
        {
			return UnconventionalMeal ? PopulateUnconventionalMeals(unconventionalMeals, section, unconventionalAddons) : PopulateMealVariants(meals, drinks, addons);
        }

		private List<MrD.Menu.Variant> PopulateVariants(List<ComboMeals> sideComboMeals, List<AddOnReference> addons)
		{
			var variantList = new List<MrD.Menu.Variant>();

			foreach (var comboMeal in sideComboMeals)
			{
				var variants = PopulateVariants(comboMeal);

				variantList.AddRange(variants.Where(variant => variant.ALaCarte is not null)
					.Select(variant => new MrD.Menu.Variant
				{
					name = variant.ALaCarte.Name == variant.Name ? variant.Name : $"{variant.ALaCarte.Name} {variant.Name}",
					id = _uniqueNumberGenerator.Next(),
					price = (float)MainItemPricing(variant),
					sku = string.IsNullOrEmpty(variant.Id) || variant.Name == TSConstants.Only 
					? $"{variant.ALaCarte.MenuItemId} : {variant.ALaCarte.Prices.FirstOrDefault()?.Price}"
					: $"{variant.Id} - {variant.ALaCarte.MenuItemId} : {variant.ALaCarte.Prices.FirstOrDefault()?.Price}",
					options = CreateVarientOption(variant, (m) => _mrdMenu.options.Add(m)),
					addons = variant.Sides is not null ? addons.Where(addon => addon.name.Contains(variant.Name.Replace("Meal", "").Trim())).ToList() : new List<AddOnReference>()
				}).ToList());

			}

			return variantList;
		}

		private void AddMenuSection(Section menuSection)
		{
			if (menuSection.items.Any())
			{
				_mrdMenu.sections.Add(menuSection);
				_mrdMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}
		}

		private List<MrD.Menu.OptionReference> CreateVarientOption(Meal meal, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			
			var mainItemOptions = meal.ALaCarte != null ? MainItemOptions(meal.ALaCarte.CondimentGroups, null , meal.Drinks, meal.Name) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			
			return optionList;
		}

		private List<MrD.Menu.OptionReference> CreateSideAddOnVariantOption(CondimentsGroups condimentGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var sideItemOptions = condimentGroups != null ? SideItemOptions(condimentGroups) : new List<Option>();
			sideItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(sideItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			return optionList;
		}

		private List<MrD.Menu.OptionReference> CreateAddOnVarientOption(ComboMealItems comboMeal, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var mainItemOptions = comboMeal != null ? MainItemOptions(comboMeal.CondimentsGroups, null, null, comboMeal.MenuItemName) : new List<Option>();
			mainItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			return optionList;

		}

		private List<MrD.Menu.OptionReference> CreateFamilyMealOption(List<ComboGroups> comboGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var mainItemCheckComplete = false;
			var mainItemCount = 0;

			foreach (var item in comboGroups)
			{
				var mainItemOptions = comboGroups != null ? MainItemFamilyMealOptions(item, item.Name, ref mainItemCheckComplete, ref mainItemCount) : new List<Option>();
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			}
			return optionList;

		}

		private List<MrD.Menu.OptionReference> CreateKingBoxMealOption(List<ComboGroups> comboGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			foreach (var item in comboGroups.Where(x => !x.Name.Contains(TSConstants.Fries)))
			{
				var mainItemOptions = new List<Option>();
				if (item.IsKingBoxMainItem || item.IsMainItem)
				{
					mainItemOptions = MainCondimentItemKingBoxMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups);
				}
				else
				{
					mainItemOptions = MainItemKingBoxMealOptions(item.ComboMealItems, item.Name);
				}
				mainItemOptions.ForEach(option => addOptionToMenu(option));
				optionList.AddRange(mainItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			}

			return optionList;
		}

		private List<Option> SideItemOptions(CondimentsGroups condimentGroups)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentGroups.Condiments)
			{

				MrD.Menu.Option category = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.MaximumCount,
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						category.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.00,
						});
					}

				}
				options.Add(category);
			}

			return options;
		}

		private List<MrD.Menu.Option> MainItemOptions(CondimentsGroups condimentsGroups, List<Sides>? sides, List<Drinks>? drinks, string mealName, bool isFamilyMeal = false)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentsGroups.Condiments)
			{

				MrD.Menu.Option option = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.CondimentRefItems.Count(),
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						option.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.00,
						});
					}
				}

				if (!option.items.Any())
				{

				}
				options.Add(option);

			}

			if (sides is not null && sides.Any())
			{
				var filteredSides = _halaal
					? sides.Where(side => !side.Name.Contains(TSConstants.Bacon))
					: sides;

				MrD.Menu.Option sideOption = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Sides {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = $"Choose a {GetMealSize(mealName).ToLower()} side"
				};
				var defaultPrice = sides.Any(x => x.IsDefault) ? sides.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

				foreach (var side in filteredSides)
				{
					sideOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = side?.Name,
						sku = $"{side?.MenuItemId} : {side?.Prices.FirstOrDefault()?.Price}" ?? $"{_uniqueNumberGenerator.Next()} : {side?.Prices.FirstOrDefault()?.Price}",
						price = side.Prices.Any() ? (side.IsDefault ? 0.00F : (float)side.Prices?.FirstOrDefault()?.Price - (float)defaultPrice) : (float)0.00
					});
				}

				if(!sideOption.items.Any())
				{

				}

				options.Add(sideOption);
			}

			if (drinks is not null && drinks.Any())
			{

				MrD.Menu.Option drinkOption = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = $"Standard Drinks {mealName}",
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.Next().ToString(),
					label = $"Choose a {GetMealSize(mealName).ToLower()} drink"
				};
				var filteredDrinks = drinks.Where(x => !TSConstants.ExcludedEspressoBeverages.Any(x.Name.Contains));
				var defaultPrice = filteredDrinks.Any(x => x.IsDefault) ? filteredDrinks.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.Price : (decimal)0.00;

				foreach (var drink in filteredDrinks.Where(x => _noShakes ? !x.DrinkTags.Any(y => y.Contains("Shakes")) : x.DrinkTags.Any()))
				{
					drinkOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.Next(),
						name = drink?.Name,
						sku = $"{drink?.MenuItemId} : {drink?.Prices.FirstOrDefault()?.Price}" ?? $"{_uniqueNumberGenerator.Next()} : {drink?.Prices.FirstOrDefault()?.Price}",
						price = drink.Prices.Any() && drink.IsDefault || ((float)drink.Prices?.FirstOrDefault()?.Price - (float)defaultPrice) < 0
						? 0.00F 
						: (float)drink.Prices?.FirstOrDefault()?.Price - (float)defaultPrice
					});
				}

				if(!drinkOption.items.Any())
				{

				}

				options.Add(drinkOption);
			}

			return options;
		}

		private string GetMealSize(string mealName)
		{
			return mealName.ToLower().Contains("medium") ? "medium" : "large";
		}

		private List<MrD.Menu.Option> MainItemKingBoxMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName)
		{
			List<Option> options = new List<Option>();

			MrD.Menu.Option category = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = mealName
			};
			var lowestDefaultMeal = FindLowestDefaultItem(comboMealItems) ?? "Default";
			var defaultPrice = comboMealItems.Any(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))) ? comboMealItems.Where(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price : (decimal)0.00;

			foreach (var item in comboMealItems)
			{

				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = $"{item?.MenuRefId.ToString()} : {item.ComboPrices?.FirstOrDefault()?.Price}",
					price = item.Tags is null || !item.Tags.Any(x => x.Contains(lowestDefaultMeal)) ? (float)item?.ComboPrices?.FirstOrDefault()?.Price - (float)defaultPrice : (float)0.00, //[TODO] : Stefan Come back to this
				});
			}
			options.Add(category);

			return options;
		}

		private List<MrD.Menu.Option> MainCondimentItemKingBoxMealOptions(CondimentsGroups condimentsGroups)
		{
			List<Option> options = new List<Option>();
			
			foreach (var condiments in condimentsGroups.Condiments)
			{
				MrD.Menu.Option option = new MrD.Menu.Option()
				{
					id = _uniqueNumberGenerator.Next(),
					name = condiments.Name,
					maximum_select = condiments.CondimentRefItems.Count(),
					minimum_select = condiments.MinimumCount,
					sku = condiments.CondimentGroupRefId.ToString(),
					label = condiments.Name
				};

				var filteredCondimentItems = _halaal ? condiments.CondimentRefItems.Where(item => !item.Name.Contains(TSConstants.Bacon))
					.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty)
					: condiments.CondimentRefItems.OrderBy(item => item.Tags is not null ? item?.Tags?.FirstOrDefault(tag => !tag.Contains(TSConstants.Multiplier)) : string.Empty);

				foreach (var condimentItem in filteredCondimentItems)
				{
					if (condimentItem.Prices is not null)
					{
						option.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.Next(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem?.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (float)condimentItem?.Prices?.FirstOrDefault()?.Price : (float)0.01,
						});

					}
				}

				if(!option.items.Any())
				{

				}
				options.Add(option);
			}
			
			return options;
		}

		private List<MrD.Menu.Option> MainItemFamilyMealOptions(ComboGroups comboGroups, string mealName, ref bool mainItemCheckComplete, ref int mainItemCount)
		{
			List<Option> options = new List<Option>();

			MrD.Menu.Option option = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = mealName
			};

			var lowestDefaultMeal = FindLowestDefaultItem(comboGroups.ComboMealItems);
			var defaultPrice = comboGroups.ComboMealItems.Any(x => lowestDefaultMeal is not null && x.Tags.Any(x => x.Contains(lowestDefaultMeal))) ? comboGroups.ComboMealItems.Where(x => x.Tags.Any(x => x.Contains(lowestDefaultMeal))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.Price : (decimal)0.00;
			defaultPrice = lowestDefaultMeal is null ? comboGroups.ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().Price : defaultPrice;

			var filteredComboMealItems = _halaal
				? comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboGroups.ComboMealItems;

			foreach (var item in filteredComboMealItems)
			{

				option.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = IsMainItem(ref mainItemCheckComplete, ref mainItemCount, comboGroups)
					? $"{item?.MenuRefId}{Constants.MainItemIdentifier} : {item?.ComboPrices.FirstOrDefault()?.Price}"
					: $"{item?.MenuRefId.ToString()} : {item?.ComboPrices.FirstOrDefault()?.Price}" ,
					price = (float)item.ComboPrices.FirstOrDefault().Price - (float)defaultPrice,
				});
			}

			if(!option.items.Any())
			{

			}
			options.Add(option);

			return options;
		}

		private List<AddOnReference> CreateStandardMealAddon(List<Sides> sideAddons, Action<Addon> addOptionToMenu, string variantName)
		{
			var addOnList = new List<AddOnReference>();

			var itemAddOns = StandardMealSideAddOns(sideAddons, variantName) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));
			
			return addOnList;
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
				addOnList.AddRange(mainItemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));
			}
			return addOnList;

		}

		private List<MrD.Menu.Addon> StandardMealSideAddOns(List<Sides> sides, string variantName)
		{
			List<Addon> addons = new List<Addon>();

			MrD.Menu.Addon addonGroup = new MrD.Menu.Addon()
			{
				id = _uniqueNumberGenerator.Next(),
				name = $"{variantName.Replace("Meal", "").Trim()} Sides",
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = "Choose Your Side",
				price_modifier = "HIGHEST_PRICE"
			};

			var filteredSides = _halaal ? sides.Where(side => !side.Name.Contains(TSConstants.Bacon))
				: sides;

			foreach (var side in filteredSides)
			{
				var defaultPrice = filteredSides?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price;
				addonGroup.items.Add(new AddonItem()
				{
					id = _uniqueNumberGenerator.Next(),
					variant_id = 0,
					sku = $"{side.MenuItemId} : {side.Prices?.FirstOrDefault()?.Price}",
					send_down_extras = true,
					send_down_options = true,
					price = (float)(side.Prices.FirstOrDefault().Price - defaultPrice)
				});
			}
			
			addons.Add(addonGroup);

			return addons;
		}

		private List<MrD.Menu.Addon> MainItemFamilyMealAddOns(ComboGroups comboGroups,
			ref bool mainItemCheckComplete, ref int mainItemCount)
		{
			List<Addon> addons = new List<Addon>();

			MrD.Menu.Addon addon = new MrD.Menu.Addon()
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
				price_modifier = "HIGHEST_PRICE"
			};

			var filteredCmbItems = _halaal ? comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
				: comboGroups.ComboMealItems;

			foreach (var item in comboGroups.ComboMealItems.Where(x => !string.IsNullOrEmpty(x.MenuItemName)))
			{
				if (item.ComboPrices is not null)
				{
					var defaultPrice = comboGroups.ComboMealItems.Where(x => !string.IsNullOrEmpty(x.MenuItemName))
						.FirstOrDefault(x => x.IsDefault || comboGroups.IsTwoForDeal).ComboPrices.FirstOrDefault().Price;
					addon.items.Add(new AddonItem()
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
						? (float)Math.Round(item.ComboPrices.FirstOrDefault().Price - defaultPrice, 2)
						: 0.00F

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


		public double MainItemPricing(Meal meal)
		{
			var burger = (double)meal.ALaCarte.Prices?.FirstOrDefault()?.Price;
			var side = meal.Sides?.FirstOrDefault(x => x.IsDefault) is not null && (bool)meal.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices.Any() ? (double)meal.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price : (double)0.00;
			var drink = meal.Drinks?.FirstOrDefault(x => x.IsDefault) is not null && (bool)meal.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices.Any() ? (double)meal.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices?.FirstOrDefault()?.Price : (double)0.00;
			
			return burger + side + drink;
		}

		public double MainFamilyMealItemPricing(List<ComboGroups> meal, string section)
		{
			var totalFamilyMeal = 0.00;
			
			meal.Select(x =>
			{
				var lowestDefaultItem = FindLowestDefaultItem(x.ComboMealItems);
				if (section == MenuSections.KidsJuniorMeals.Humanize() && x.Name.Contains(TSConstants.Drinks) || section == MenuSections.Favourites.Humanize() && (x.Name.Contains(TSConstants.Sides)
				||  x.Name.Contains(TSConstants.Drinks))
				|| (section == (MenuSections.KingValueMeals.Humanize()) || section == MenuSections.FamilyMeals.Humanize()) && (x.Name.Contains(TSConstants.FriesSmall) || x.Name.Contains(TSConstants.Drinks)))
				{
					totalFamilyMeal += (double)x.ComboMealItems.FirstOrDefault(x => x.Tags.Any(tag => tag.Contains(lowestDefaultItem))).ComboPrices.FirstOrDefault().Price;
				}
				else
				{
					totalFamilyMeal += (double)x.ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().Price;
				}
			
				return totalFamilyMeal;
			}).ToList();


			return totalFamilyMeal;
		}

		public double MainAddOnItemPricing(ComboMealItems meal)
		{
			var total = meal.ComboPrices.Select(x => x.Price).Sum();

			return (double)total;
		}

		public static string? FindLowestDefaultItem(IEnumerable<ComboMealItems> comboMealItems)
		{
			Regex regex = new Regex(@"Default \d+");

			return comboMealItems
		   .Where(item => item != null && item.Tags != null)
		   .SelectMany(item => item.Tags.Where(tag => tag != null))
		   .Select(tag => new
		   {
			   Tag = tag,
			   Match = regex.Match(tag),
			   Success = regex.Match(tag).Success
		   })
		   .Where(x => x.Match.Success)
		   .OrderBy(x => x.Match.Value)
		   .Select(x => x.Tag)
		   .FirstOrDefault();
		}

	}
}
