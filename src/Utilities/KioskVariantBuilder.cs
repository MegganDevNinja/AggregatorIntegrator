using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Common;
using Kiosk.Menu;
using Microsoft.Extensions.Options;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using Utilities.Services;

namespace Utilities
{
	public class KioskVariantBuilder : IKioskVariantBuilder
	{
		private KioskVariant _variant = new();
		private UniqueId _uniqueNumberGenerator = new();
		private readonly MenuGenerationSettings _settings;

		public KioskVariantBuilder(IOptions<MenuGenerationSettings> settings)
		{
			_settings = settings.Value;
		}


		public IKioskVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string comboMealId, string variantSize = default!)
		{
			var comboMealItem = comboGroup?.ComboMealItems?.FirstOrDefault();
			
			var name = variantSize == TSConstants.Only || variantSize == TSConstants.StandaloneMeal
				? comboMealItem?.MenuItemName
				: variantSize == TSConstants.MediumMeal
				? TSConstants.Medium
				: TSConstants.LargeMealTitle;

			var subtitle = variantSize == TSConstants.Only || variantSize == TSConstants.StandaloneMeal
									? string.Empty
									: variantSize == TSConstants.MediumMeal
									? TSConstants.MediumMealSubtitle
									: TSConstants.LargeMealSubtitle;

			var sku = variantSize == TSConstants.Only
				? comboMealItem?.MenuRefId
				: variantSize == TSConstants.MediumMeal
				? $"{comboGroup?.ComboMealId} - {comboMealItem?.MenuRefId}"
				: $"{comboGroup?.ComboMealId} - {comboMealItem?.MenuRefId} - L";

			_variant = new KioskVariant
			{
				name = name,
				subtitle = subtitle,
				print_name = (variantSize == TSConstants.Only ? comboGroup?.Name : $"{comboGroup?.Name} ({name})") ?? string.Empty,
				image_url = comboGroup?.ImageUrl ?? string.Empty,
				id = _uniqueNumberGenerator.NextSet(),
				sku = sku,
				price = comboMealItem?.ComboPrices?.FirstOrDefault()?.Price,
				ordering_price = comboMealItem?.ComboPrices?.FirstOrDefault()?.Price
			};

			return this;
		}



		public IKioskVariantBuilder ConfigureAddons(ComboGroups comboGroup, string variantSize, ref bool addonSectionCreated, List<AddOnReference> addons, KioskMenu kioskMenu, bool isStandardMeal = false,
			bool isMainGroup = false)
		{
			if (comboGroup is not null)
			{
				var addonSections = new List<Kiosk.Menu.Section>();
				var variantIdDictionary = new Dictionary<string, int>();
				var sectionAddons = new List<AddOnReference>();

				if (comboGroup.ComboMealItems.Any())
				{
					if (isStandardMeal && !addonSectionCreated)
					{
						var groups = comboGroup.ComboMealItems
								.GroupBy(item =>
									_settings.LargeSides.Any(side => item.MenuItemName.Contains(side, StringComparison.OrdinalIgnoreCase)) ? TSConstants.Large :
									_settings.MediumSides.Any(side => item.MenuItemName.Contains(side, StringComparison.OrdinalIgnoreCase)) ? TSConstants.Medium :
									item.MenuItemName)
								.ToDictionary(g => g.Key, g => g.ToList());

						foreach (var sidesGroup in groups)
						{
							sectionAddons.AddRange(CreateAddons(comboGroup, kioskMenu, isMainGroup, ref addonSectionCreated, addonSections, variantIdDictionary, sidesGroup.Value, sidesGroup.Key));
						}

						addons.AddRange(sectionAddons);
					}
					else if (!isStandardMeal)
					{
						sectionAddons = CreateAddons(comboGroup, kioskMenu, isMainGroup, ref addonSectionCreated, addonSections, variantIdDictionary, comboGroup.ComboMealItems);
						addons.AddRange(sectionAddons);
					}
				}

				_variant.addons.AddRange(sectionAddons);
			}

			return this;
		}

		private List<AddOnReference> CreateAddons(ComboGroups comboGroup, KioskMenu kioskMenu, bool isMainGroup, ref bool addonSectionCreated, List<Kiosk.Menu.Section> addonSections, Dictionary<string, int> variantIdDictionary,
			List<ComboMealItems> comboMealItems, string sideGroupKey = "")
		{
			var addons = new List<AddOnReference>();
			addons.AddRange(CreateStandardMealAddon(comboMealItems, m => kioskMenu.addons.Add(m), sideGroupKey, comboGroup?.Name, isMainGroup));
			var addonSection = GenerateAddonSection(comboMealItems, sideGroupKey, variantIdDictionary, kioskMenu, comboGroup?.Name, ref addonSectionCreated);
			addonSections.Add(addonSection);

			addonSections.ForEach(section =>
			{
				if (section.items.Any())
				{
					kioskMenu.sections.Add(section);
					kioskMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.NextSet());
				}
			});

			return addons;
		}

		private List<AddOnReference> CreateStandardMealAddon(List<ComboMealItems> comboMealItems, Action<Addon> addOptionToMenu, string variantName, string groupName,
			bool isMainGroup = false)
		{
			var addOnList = new List<AddOnReference>();

			var itemAddOns = StandardMealSideAddOns(comboMealItems, variantName, groupName, isMainGroup) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new AddOnReference(x)));

			return addOnList;
		}

		private List<Addon> StandardMealSideAddOns(List<ComboMealItems> comboMealItems, string variantName, string groupName, bool isMainGroup = false)
		{
			List<Addon> addons = new List<Addon>();

			var mediumSides = comboMealItems?.Where(item => _settings.MediumSides.Any(side => item.MenuItemName == side)) ?? new List<ComboMealItems>();
			var largeSides = comboMealItems?.Except(mediumSides);

			var name = variantName == TSConstants.Medium || variantName == TSConstants.Large
			? $"{variantName} {TSConstants.Sides}"
			: groupName;

			Addon addonGroup = new Addon()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = name,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = $"Choose Your {groupName}",
				price_modifier = "HIGHEST_PRICE"
			};

			foreach (var item in comboMealItems)
			{
				var defaultItem = GetLowestDefaultItem(comboMealItems);
				addonGroup.items.Add(new AddonItem()
				{
					id = _uniqueNumberGenerator.NextSet(),
					variant_id = 0,
					sku = isMainGroup
					? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices?.FirstOrDefault()?.Price}"
					: $"{item.MenuRefId} : {item.ComboPrices?.FirstOrDefault()?.Price}",
					send_down_extras = true,
					send_down_options = true,
					price = item.IsDefaultKingSizeComboItems
					? 0
					: defaultItem?.ComboPrices is null
					? (decimal)(item?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
					: (decimal)(item.ComboPrices?.FirstOrDefault()?.Price - defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0),
					ordering_price = item?.ComboPrices?.FirstOrDefault()?.Price ?? 0
				});
			}

			addons.Add(addonGroup);

			return addons;
		}

		private Kiosk.Menu.Section GenerateAddonSection(List<ComboMealItems> comboMealItems, string variantKey, Dictionary<string, int> variantIdDictionary, KioskMenu kioskMenu,
			string groupName, ref bool addonSectionCreated)
		{
			var addonSection = new Kiosk.Menu.Section
			{
				id = _uniqueNumberGenerator.NextSet(),
				sku = "No Sku",
				name = $"Addons for {variantKey} {groupName}".Trim(),
				availability = new Availability
				{
					status = "hidden_addon"
				}
			};

			addonSection.items.AddRange(comboMealItems.Select(item =>
			{
				var defaultItem = GetLowestDefaultItem(comboMealItems);
				var variantID = _uniqueNumberGenerator.NextSet();
				var price = item.IsDefaultKingSizeComboItems
				? 0
				: defaultItem?.ComboPrices is null
				? (item?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
				: (item.ComboPrices?.FirstOrDefault()?.Price - defaultItem.ComboPrices?.FirstOrDefault()?.Price ?? 0);
				variantIdDictionary.TryAdd(item.MenuRefId, variantID);
				return new Item
				{
					name = item.MenuItemName,
					id = _uniqueNumberGenerator.NextSet(),
					sku = _uniqueNumberGenerator.NextSet().ToString(),
					visible = true,
					variants = new List<KioskVariant>
					{
						new KioskVariant
						{
							name = item.MenuItemName,
							id = variantID,
							price = price,
							sku = item?.MenuRefId,
							options = CreateSideAddOnVariantOption(item.CondimentsGroups, (m) => kioskMenu.options.Add(m)),
							visible = false
						}
					}
				};
			}));

			addonSectionCreated = true;

			kioskMenu.addons.LastOrDefault()?.items.ForEach(item =>
			{

				var sku = item.sku.Contains(Constants.MainItemIdentifier)
				? item.sku.Replace(Constants.MainItemIdentifier, "").Trim()
				: item.sku;
				variantIdDictionary.TryGetValue(sku.Split(":")[0].Trim(), out var variantId);
				if (variantId != 0)
				{
					item.variant_id = variantId;
				}
			});

			return addonSection;
		}

		private List<OptionReference> CreateSideAddOnVariantOption(CondimentsGroups condimentGroups, Action<Option> addOptionToMenu)
		{
			var optionList = new List<OptionReference>();
			var sideItemOptions = condimentGroups != null ? SideItemOptions(condimentGroups) : new List<Option>();
			sideItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(sideItemOptions.Select(x => new OptionReference(x)));
			return optionList;
		}

		private List<Option> SideItemOptions(CondimentsGroups condimentGroups)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentGroups.Condiments)
			{

				Option option = new Option()
				{
					id = _uniqueNumberGenerator.NextSet(),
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
						option.items.Add(new Item()
						{
							id = _uniqueNumberGenerator.NextSet(),
							name = condimentItem?.Name,
							sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
							price = condimentItem.Prices.Any() ? (condimentItem?.Prices?.FirstOrDefault()?.Price ?? 0) : 0m,
						});
					}

				}
				options.Add(option);
			}

			return options;
		}

		public IKioskVariantBuilder PopulateAddons(List<AddOnReference> addons)
		{
			_variant.addons.AddRange(addons);
			return this;
		}

		public IKioskVariantBuilder ConfigureOptions(ComboGroups comboGroup, KioskMenu kioskMenu = default!, string excludedVariantSize = default!, 
			string variantSize = default!, List<OptionReference> options = default!)
		{
			var variantOptions = CreateVariantOptions(comboGroup, excludedVariantSize, variantSize, (m) => kioskMenu.options.Add(m));
			
			if(options is not null)
			{
				options.AddRange(variantOptions);
			}

			_variant.options.AddRange(variantOptions);

			return this;
		}

		public IKioskVariantBuilder PopulateOptions(List<OptionReference> options, string variant = default!, string groupName = default!)
		{
			var variantOptions = new List<OptionReference>();
			
			if(variant == TSConstants.StandaloneMeal)
			{
				var name = groupName == TSConstants.Sides
					? "Choose Your Side"
					: groupName == TSConstants.Drinks
					? "Choose Your Drink"
					: $"Choose Your {groupName}";

				foreach (var option in options.Where(op => op.name.Contains(name)))
				{
					_variant.options.Add(option);

					if (option.name.Contains("Side") || option.name.Contains(TSConstants.Fries))
						_variant.options.AddRange(options.Where(option => option.name.Contains("SACHET")));
				}

			}
			else
			{
				if(!string.IsNullOrEmpty(variant))
				{
					foreach (var option in options.Where(op => op.name.Contains(variant)))
					{
						if (!_variant.options.Any(op => op.name == option.name))
							_variant.options.Add(option);

						if (option.name.Contains("Side"))
							_variant.options.AddRange(options.Where(option => option.name.Contains("SACHET")));
					}
				}
			}

			return this;
		}

		private List<OptionReference> CreateVariantOptions(ComboGroups comboGroups, string excludedVariantSize, string variantSize, Action<Option> addOptionToMenu)
		{
			var optionList = new List<OptionReference>();
			if (comboGroups is not null)
			{
				if (!comboGroups.IsMainGroup)
				{
					var drinkOptions = ConfigureDrinkOptions(comboGroups, excludedVariantSize, variantSize) ?? new List<Option>();
					drinkOptions.ForEach(option => addOptionToMenu(option));
					optionList.AddRange(drinkOptions.Select(x => new OptionReference(x)));
				}
				else
				{

					var condimentOptions = ConfigureCondimentOptions(comboGroups);
					condimentOptions.ForEach(option => addOptionToMenu(option));
					optionList.AddRange(condimentOptions.Select(x => new OptionReference(x)));
				}
			}
			return optionList;
		}

		public IKioskVariantBuilder ConfigureStandaloneOptions(ComboGroups comboGroup, KioskMenu kioskMenu = default!, string excludedVariantSize = default!,
			string variantSize = default!, List<OptionReference> options = default!)
		{
			var variantOptions = CreateVariantOptions(comboGroup, excludedVariantSize, variantSize, (m) => kioskMenu.options.Add(m));

			if (options is not null)
			{
				options.AddRange(variantOptions);
			}

			_variant.options.AddRange(variantOptions);

			return this;
		}

		private List<Option> ConfigureDrinkOptions(ComboGroups comboGroups, string excludedVariantSize, string variantSize)
		{
			List<Option> options = new List<Option>();

			var optionName = comboGroups.Name.Contains(TSConstants.Sides)
				? $"Choose Your {variantSize} Side"
				: comboGroups.Name.Contains(TSConstants.Drinks)
				? $"Choose Your {variantSize} Drink"
				: $"Choose Your {comboGroups.Name}";
			var optionId = _uniqueNumberGenerator.NextSet();

			Option option = new Option()
			{
				id = optionId,
				name = optionName,
				maximum_select = 1,
				minimum_select = 1,
				sku = _uniqueNumberGenerator.NextSet().ToString(),
				label = optionName
			};

			var filteredComboMealItems = comboGroups.Name.Contains(TSConstants.Sides)
				? GetMealSides(comboGroups, variantSize)
				: GetMealDrinks(comboGroups, variantSize, excludedVariantSize);

			var defaultItem = GetLowestDefaultItem(filteredComboMealItems);
			var defaultPrice = (defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);

			foreach (var item in filteredComboMealItems)
			{
				option.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.NextSet(),
					name = item?.MenuItemName ?? string.Empty,
					sku = comboGroups.Name.Contains(TSConstants.Sides)
					? $"{item?.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}"
					: $"{item?.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(item?.Tags)}",
					price = (item?.ComboPrices?.FirstOrDefault()?.Price ?? 0) - defaultPrice < 0
					? 0m
					: (item?.ComboPrices?.FirstOrDefault()?.Price ?? 0) - defaultPrice,
					ordering_price = item?.ComboPrices?.FirstOrDefault()?.Price
				});
			}

			options.Add(option);

			return options;
		}

		public IKioskVariantBuilder ConfigureSideOptions(CondimentsGroups condiments, Action<Option> addOptionToMenu, List<OptionReference> options)
		{
			var sideCondimentOptions = new List<Option>();
			
			foreach(var condiment in condiments.Condiments)
			{
				var sideCondimentOption = PopulateCondimentOptions(condiment);
				sideCondimentOptions.Add(sideCondimentOption);
				options.Add(sideCondimentOption);
				_variant.options.Add(sideCondimentOption);
			}

			sideCondimentOptions.ForEach(option => addOptionToMenu(option));
			return this;
		}

		
		public IKioskVariantBuilder ConfigureStandaloneOptions(List<ComboGroups> comboGroups, bool newVariant, Action<Option> addOptionToMenu)
		{
			_variant = newVariant ? new KioskVariant() : _variant;
			_variant.sku = !string.IsNullOrEmpty(_variant.sku)
				? _variant.sku
				: comboGroups?.FirstOrDefault()?.ComboMealId ?? _uniqueNumberGenerator.NextSet().ToString();
			
			var mainItemOptions = new List<Option>();
			List<Option> condimentOptions = new List<Option>();
			int mainItemCount = 0;

			foreach(var group in comboGroups)
			{
				mainItemCount++;
				var optionName = group.IsMainGroup && group.ComboMealItems.Count() == 1
					? $"Choose Your {group?.ComboMealItems.FirstOrDefault()?.MenuItemName}"
					: $"Choose Your {group.Name}";

				var optionId = _uniqueNumberGenerator.NextSet();

				Option option = new Option()
				{
					id = optionId,
					name = optionName,
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.NextSet().ToString(),
					label = optionName
				};

				foreach (var item in group?.ComboMealItems)
				{
					condimentOptions = new List<Option>();
					var condiments = item.CondimentsGroups.Condiments.Select(condiment =>
					PopulateCondimentOptions(condiment)).ToList();

					condimentOptions.AddRange(condiments);

					option.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.NextSet(),
						name = item?.MenuItemName ?? string.Empty,
						image_url = item?.ImageUrl ?? string.Empty,
						sku = (mainItemCount < 2 && group.IsMainGroup && (group.ComboMealItems.Count() > 1)) || (group.IsTwoForDeal && mainItemCount == 1)
						? $"{item?.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.MainItemIdentifier}"
						: group.IsMainGroup && mainItemCount < 2
						? $"{group.ComboMealId} - {item.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}"
						: $"{item.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}",
						price = group.IsMainGroup || group.IsMainItem || item.IsDefaultKingSizeComboItems
						? 0
						: item?.ComboPrices?.FirstOrDefault()?.Price,
						ordering_price = item?.ComboPrices?.FirstOrDefault()?.Price,
					});

					condimentOptions.ForEach(co => addOptionToMenu(co));
				}

				_variant.options.Add(option);
				_variant.options.AddRange(condimentOptions.Select(co => new OptionReference(co)));
				mainItemOptions.Add(option);
				//condimentOptions.AddRange(condimentOptions);
			}

			mainItemOptions.ForEach(mo => addOptionToMenu(mo));
			//condimentOptions.ForEach(co => addOptionToMenu(co));
			return this;
		}

		public IKioskVariantBuilder ConfigureStandaloneOptions(List<ComboGroups> comboGroups, List<OptionReference> options, Action<Kiosk.Menu.Option> addOptionToMenu,
			bool isTwoForDeal = false)
		{
			var test = isTwoForDeal
				? comboGroups.Take(2)
				: options.Any(option => !comboGroups.Any(group => group.Name.Contains(option.name)))
				? comboGroups.Where(group => !options.Any(option => option.name.Contains(group.Name))).ToList()
				: comboGroups;

			var filteredComboGroups = isTwoForDeal
				? comboGroups.Take(2)
				: comboGroups.Any(group => group.Name.Contains(TSConstants.DrinksSmall))
				? comboGroups.Where(group => group.Name.Contains(TSConstants.DrinksSmall))
				: comboGroups.Any(group => group.Name.Contains(TSConstants.FriesSmall))
				? comboGroups.Where(group => group.Name.Contains(TSConstants.FriesSmall)).Take(1)
				: comboGroups;

			var standaloneOptions = new List<Option>();
			foreach(var group in filteredComboGroups)
			{
				var optionName = group.Name.Contains(TSConstants.Sides) && !group.Name.Contains(TSConstants.SidesKingJr)
					? $"Choose Your Side"
					: group.Name.Contains(TSConstants.Drinks) && !group.Name.Contains(TSConstants.Small)
					? $"Choose Your Drink"
					: $"Choose Your {group.Name}";

				var optionId = _uniqueNumberGenerator.NextSet();

				Option option = new Option()
				{
					id = optionId,
					name = optionName,
					maximum_select = 1,
					minimum_select = 1,
					sku = _uniqueNumberGenerator.NextSet().ToString(),
					label = optionName
				};

				var defaultItem = GetLowestDefaultItem(group.ComboMealItems);
				var defaultPrice = (defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);

				foreach (var item in group?.ComboMealItems)
				{
					var sku = group.Name.Contains(TSConstants.Sides) || group.Name.Contains(TSConstants.FriesSmall) || group.Name.Contains(TSConstants.Toy)
						? $"{item?.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}"
						: $"{item?.MenuRefId}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(item?.Tags)}";
					
					option.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.NextSet(),
						name = item?.MenuItemName ?? string.Empty,
						image_url = item?.ImageUrl ?? string.Empty,
						sku = sku,
						price = item?.ComboPrices?.FirstOrDefault()?.Price - defaultPrice,
						ordering_price = item?.ComboPrices?.FirstOrDefault()?.Price,
						//options = 
					});
				}

				standaloneOptions.Add(option);
				options.Add(option);
			}

			standaloneOptions.ForEach(option => addOptionToMenu(option));
			return this;
		}




		private List<Option> ConfigureCondimentOptions(ComboGroups comboGroups)
		{
			List<Option> options = new List<Option>();

			if (!comboGroups.ComboMealItems.Any())
			{
				foreach (var condiment in comboGroups?.CondimentGroups?.Condiments ?? new List<PoS.TransactionServices.DTO.Condiments>())
				{
					options.Add(PopulateCondimentOptions(condiment));
				}
			}
			else
			{
				foreach (var item in comboGroups.ComboMealItems)
				{
					if (item.CondimentsGroups.Condiments.Any())
					{
						foreach (var condiment in item.CondimentsGroups.Condiments)
						{
							options.Add(PopulateCondimentOptions(condiment));
						}
					}
				}
			}
			return options;
		}

		private Option PopulateCondimentOptions(Condiments condiment)
		{
			Option condimentOption = new Option()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = condiment.Name,
				maximum_select = condiment.MaximumCount,
				minimum_select = condiment.MinimumCount,
				sku = condiment.CondimentGroupRefId.ToString() ?? string.Empty,
				label = condiment.Name
			};

			foreach (var condimentItem in condiment.CondimentRefItems)
			{
				if (condimentItem.Prices is not null && condimentItem.Prices.Any())
				{
					condimentOption.items.Add(new Item()
					{
						id = _uniqueNumberGenerator.NextSet(),
						name = condimentItem?.Name ?? string.Empty,
						image_url = condimentItem?.ImageUrl ?? string.Empty,
						sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier}",
						price = condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice,
						ordering_price = condimentItem?.Prices?.FirstOrDefault()?.FormattedPrice,
						has_multiplier = condimentItem?.Tags is not null ? condimentItem.Tags.Any(tag => tag.Contains(TSConstants.Multiplier)) : false
					});
				}
			}
			return condimentOption;
		}

		public IKioskVariantBuilder ConfigureVariantPrice(TSComboMeals comboMeal, string variantSize)
		{
			if (comboMeal.IsKingSizeCmb)
			{
				foreach (var item in comboMeal.ComboGroups)
				{
					var defaultItem = GetLowestDefaultItem(item?.ComboMealItems ?? new List<ComboMealItems>());

					defaultItem = defaultItem?.ComboPrices is null
						? item?.ComboMealItems.FirstOrDefault(x => x.IsDefaultKingSizeComboItems)
						: defaultItem;

					_variant.price += (defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);
				}

				return this;
			}

			var mainItemPrice = comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price ?? 0;
			var sides = GetMealSides(comboMeal?.ComboGroups?.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Sides))
				?? new ComboGroups(), variantSize);
			var drinks = GetMealDrinks(comboMeal?.ComboGroups?.FirstOrDefault(grp => grp.Name.Contains(TSConstants.Drinks))
				?? new ComboGroups(), variantSize, variantSize) ?? new List<ComboMealItems>();

			var defaultSide = GetLowestDefaultItem(sides ?? new List<ComboMealItems>());
			var defaultDrink = GetLowestDefaultItem(drinks ?? new List<ComboMealItems>());


			_variant.price = variantSize switch
			{
				TSConstants.Only => mainItemPrice,
				TSConstants.MediumMeal or TSConstants.LargeMeal or TSConstants.StandaloneMeal => mainItemPrice
												+ (defaultSide.ComboPrices?.FirstOrDefault()?.Price ?? 0)
												+ (defaultDrink.ComboPrices?.FirstOrDefault()?.Price ?? 0)
			};

			if (comboMeal.IsTwoForDeal)
				_variant.price = _variant.price * 2;

			return this;
		}

		public IKioskVariantBuilder ConfigureVariantPrice(string variantSize, ComboGroups alacarteItem, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!)
		{
			var mainItemPrice = (alacarteItem?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price ?? 0);

			var defaultSide = variantSize != TSConstants.Only ? GetLowestDefaultItem(sides ?? new List<ComboMealItems>()) : new ComboMealItems();
			var defaultDrink = variantSize != TSConstants.Only ? GetLowestDefaultItem(drinks ?? new List<ComboMealItems>()) : new ComboMealItems();

			_variant.price = variantSize switch
			{
				TSConstants.Only => mainItemPrice,
				TSConstants.MediumMeal or TSConstants.LargeMeal => mainItemPrice
												+ (defaultSide.ComboPrices?.FirstOrDefault()?.Price ?? 0)
												+ (defaultDrink.ComboPrices?.FirstOrDefault()?.Price ?? 0)
			};

			return this;
		}

		public IKioskVariantBuilder ConfigureMainItem(TSComboMeals comboMeal)
		{
			_variant = new KioskVariant
			{
				name = comboMeal.Name,
				id = _uniqueNumberGenerator.NextSet(),
				sku = $"{comboMeal.ComboMealId} - " +
				$"{comboMeal?.ComboGroups?.FirstOrDefault(group => group.IsMainGroup)?.ComboMealItems?.FirstOrDefault()?.MenuRefId} - {Constants.OptionsUniqueIdentifier}" +
				$"{_uniqueNumberGenerator.NextSet()}"
			};
			return this;
		}

		public IKioskVariantBuilder ConfigureOutlierItems(ComboGroups comboGroup, TSComboMeals comboMeal)
		{
			var sku = comboMeal.IsBeverage
				? $"{comboGroup.MenuItemId}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(comboMeal?.Tags)}"
				: comboGroup?.MenuItemId;

			_variant = new KioskVariant
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = comboGroup?.Name,
				image_url = comboMeal?.ImageUrl ?? string.Empty,
				sku = sku,
				price = (comboGroup?.Prices?.Price ?? 0),
				ordering_price = comboGroup?.Prices?.Price ?? 0
				
			};

			return this;
		}

		private List<ComboMealItems> GetMealDrinks(ComboGroups comboGroups, string variantSize, string excludedVariantSize)
		{
			return variantSize == TSConstants.Only
				? new List<ComboMealItems>()
				: comboGroups.ComboMealItems.Where(item => !item.MenuItemName.Contains(excludedVariantSize)).ToList() ?? new List<ComboMealItems>();
		}

		private List<ComboMealItems> GetMealSides(ComboGroups comboGroups, string variantSize)
		{
			return variantSize == TSConstants.Medium
				? comboGroups.ComboMealItems.Where(item => _settings.MediumSides.Any(item.MenuItemName.Equals)).ToList()
				: variantSize == TSConstants.Large
				? comboGroups.ComboMealItems.Where(item => _settings.LargeSides.Any(item.MenuItemName.Equals)).ToList() ?? new List<ComboMealItems>()
				: comboGroups.ComboMealItems;
		}

		public ComboMealItems GetLowestDefaultItem(List<ComboMealItems> comboMealItems)
		{
			var lowestTag = comboMealItems
						.SelectMany(item => item.Tags.Any() ? item.Tags : Enumerable.Empty<string>())
						.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
						.OrderBy(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var num) ? num : int.MaxValue)
						.FirstOrDefault() ?? string.Empty;

			return comboMealItems.FirstOrDefault(item => item.Tags.Any(tag => tag.Contains(lowestTag))) ?? new ComboMealItems();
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

		public KioskVariant BuildVariant() => _variant;
	}
}
