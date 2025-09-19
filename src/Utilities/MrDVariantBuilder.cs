using System.Collections.Generic;
using Common;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Orders;
using Utilities.Services;


namespace Utilities
{
	public class MrDVariantBuilder : IMrDVariantBuilder
	{
		private MrD.Menu.MrDVariant _variant = new();
		private List<AddOnReference> _addons = new();
		private UniqueId _uniqueNumberGenerator = new();
		private readonly MenuGenerationSettings _settings;

		public MrDVariantBuilder(IOptions<MenuGenerationSettings> settings)
		{
			_settings = settings.Value;
		}

		public IMrDVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string comboMealId, string variantSize = default!)
		{
			var variantName = !string.IsNullOrEmpty(variantSize) ? $"{comboGroup?.Name} {variantSize}" : comboGroup.Name;
			var comboMealItem = comboGroup?.ComboMealItems?.FirstOrDefault();
			_variant = new MrD.Menu.MrDVariant
			{
				name = variantName,
				id = _uniqueNumberGenerator.NextSet(),
				sku = variantSize == TSConstants.Only
				? $"{comboMealItem?.MenuRefId} : {comboMealItem?.ComboPrices.FirstOrDefault()?.Price}"
				: $"{comboMealId} - {comboMealItem?.MenuRefId} : {comboMealItem?.ComboPrices.FirstOrDefault()?.Price}"
			};

			return this;
		}

		public IMrDVariantBuilder ConfigureAddons(ComboGroups comboGroup, string variantSize, ref bool addonSectionCreated, List<AddOnReference> addons, MrDMenu mrDMenu, bool isStandardMeal = false,
			bool isMainGroup = false)
		{
			if (comboGroup is not null)
			{
				var addonSections = new List<MrD.Menu.Section>();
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
							sectionAddons.AddRange(CreateAddons(comboGroup, mrDMenu, isMainGroup, ref addonSectionCreated, addonSections, variantIdDictionary, sidesGroup.Value, sidesGroup.Key));
						}

						addons.AddRange(sectionAddons);
					}
					else if(!isStandardMeal)
					{
						sectionAddons = CreateAddons(comboGroup, mrDMenu, isMainGroup, ref addonSectionCreated, addonSections, variantIdDictionary, comboGroup.ComboMealItems);
						addons.AddRange(sectionAddons);
					}
				}

				_variant.addons.AddRange(sectionAddons);
			}

			return this;
		}

		private List<AddOnReference> CreateAddons(ComboGroups comboGroup, MrDMenu mrDMenu, bool isMainGroup, ref bool addonSectionCreated, List<MrD.Menu.Section> addonSections, Dictionary<string, int> variantIdDictionary, 
			List<ComboMealItems> comboMealItems, string sideGroupKey = "")
		{
			var addons = new List<AddOnReference>();
			addons.AddRange(CreateStandardMealAddon(comboMealItems, m => mrDMenu.addons.Add(m), sideGroupKey, comboGroup?.Name, comboGroup.IsMegaKingBox, isMainGroup));
			var addonSection = GenerateAddonSection(comboMealItems, sideGroupKey, variantIdDictionary, mrDMenu, comboGroup.Name, comboGroup.IsMegaKingBox, ref addonSectionCreated);
			addonSections.Add(addonSection);

			addonSections.ForEach(section =>
			{
				if (section.items.Any())
				{
					mrDMenu.sections.Add(section);
					mrDMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.NextSet());
				}
			});

			return addons;
		}

		public IMrDVariantBuilder PopulateAddons(List<AddOnReference> addons)
		{
			_variant.addons.AddRange(addons);
			return this;
		}

		public IMrDVariantBuilder ConfigureOptions(ComboGroups comboGroup, MrDMenu mrDMenu, string excludedVariantSize, 
			string variantSize, bool petBottleStore = false)
		{
			_variant.options.AddRange(CreateVariantOptions(comboGroup, excludedVariantSize, variantSize, petBottleStore, (m) => mrDMenu.options.Add(m)));

			return this;
		}

		private List<MrD.Menu.OptionReference> CreateVariantOptions(ComboGroups comboGroups, string excludedVariantSize, string variantSize, bool petBottleStore,
			Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			if (comboGroups is not null)
			{
				if ((comboGroups.ComboMealItems.Any(item => !item.CondimentsGroups.Condiments.Any()) && !comboGroups.IsMainGroup)
					|| (comboGroups.IsMegaKingBox && comboGroups.IsMainGroup))
				{
					var drinkOptions = ConfigureDrinkOptions(comboGroups, excludedVariantSize, variantSize, petBottleStore) ?? new List<MrD.Menu.Option>();
					drinkOptions.ForEach(option => addOptionToMenu(option));
					optionList.AddRange(drinkOptions.Select(x => new MrD.Menu.OptionReference(x)));
				}
				else
				{
					var condimentOptions = ConfigureCondimentOptions(comboGroups);
					condimentOptions.ForEach(option => addOptionToMenu(option));
					optionList.AddRange(condimentOptions.Select(x => new MrD.Menu.OptionReference(x)));
				}
			}
			return optionList;
		}

		private List<Option> ConfigureDrinkOptions(ComboGroups comboGroups, string excludedVariantSize, string variantSize, bool petBottleStore)
		{
			List<MrD.Menu.Option> options = new List<MrD.Menu.Option>();
			var optionName = variantSize == TSConstants.StandaloneMeal 
				? comboGroups?.Name 
				: $"Standard Drinks {variantSize}";

			MrD.Menu.Option drinkOption = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = optionName,
				maximum_select = 1,
				minimum_select = 1,
				sku = _uniqueNumberGenerator.NextSet().ToString(),
				label = $"Choose Your {comboGroups?.Name}"
			};

			var filteredDrinks = variantSize == TSConstants.StandaloneMeal && !petBottleStore
				? comboGroups?.ComboMealItems.Where(x => !TSConstants.ExcludedEspressoBeverages.Any(x.MenuItemName.Contains)
				&& !x.MenuItemName.Contains("500ml")).ToList()
				: !petBottleStore || excludedVariantSize == TSConstants.Large
				? comboGroups?.ComboMealItems.Where(x => !TSConstants.ExcludedEspressoBeverages.Any(x.MenuItemName.Contains)
					&& !x.MenuItemName.Contains("500ml") && !x.MenuItemName.Contains(excludedVariantSize ?? string.Empty)).ToList()
				: comboGroups?.ComboMealItems.Where(x => !TSConstants.ExcludedEspressoBeverages.Any(x.MenuItemName.Contains)
					&& !x.MenuItemName.Contains(excludedVariantSize)).ToList();

			var defaultItem = GetLowestDefaultItem(filteredDrinks);
			var defaultPrice = (float)(defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);

			foreach (var drink in filteredDrinks)
			{
				drinkOption.items.Add(new MrD.Menu.Item()
				{
					id = _uniqueNumberGenerator.NextSet(),
					name = drink?.MenuItemName,
					sku = $"{drink?.MenuRefId} : {drink?.ComboPrices.FirstOrDefault()?.Price}",
                    price = (float)(((drink?.ComboPrices?.FirstOrDefault()?.Price ?? 0m)) - (decimal)defaultPrice) < 0 || comboGroups.IsMegaKingBox
					? 0.00F
					: (float)(drink?.ComboPrices?.FirstOrDefault()?.Price ?? 0) - defaultPrice
				});
			}

			options.Add(drinkOption);

			return options;
		}

		private List<MrD.Menu.Option> ConfigureCondimentOptions(ComboGroups comboGroups)
		{
			List<MrD.Menu.Option> options = new List<MrD.Menu.Option>();

			if (!comboGroups.ComboMealItems.Any())
			{
				foreach (var condiment in comboGroups?.CondimentGroups?.Condiments ?? new List<PoS.TransactionServices.DTO.Condiments>())
				{
					PopulateCondimentOptions(options, condiment);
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
							PopulateCondimentOptions(options, condiment);
						}
					}
				}
			}
			return options;
		}

		private void PopulateCondimentOptions(List<Option> options, PoS.TransactionServices.DTO.Condiments condiment)
		{
			MrD.Menu.Option condimentOption = new MrD.Menu.Option()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = condiment.Name,
				maximum_select = condiment.CondimentRefItems.Count(),
				minimum_select = condiment.MinimumCount,
				sku = condiment.CondimentGroupRefId.ToString(),
				label = condiment.Name
			};

			foreach (var condimentItem in condiment.CondimentRefItems)
			{
				if (condimentItem.Prices is not null)
				{
					condimentOption.items.Add(new MrD.Menu.Item()
					{
						id = _uniqueNumberGenerator.NextSet(),
						name = condimentItem?.Name,
						sku = $"{condimentItem?.CondimentId} {Constants.MainItemCondimentsIdentifier} : {condimentItem.Prices.FirstOrDefault()?.Price}",
						price = condimentItem.Prices.Any() ? (float)(condimentItem?.Prices?.FirstOrDefault()?.Price ?? 0) : (float)0.00,
					});
				}
			}
			options.Add(condimentOption);
		}

		private List<AddOnReference> CreateStandardMealAddon(List<ComboMealItems> comboMealItems, Action<Addon> addOptionToMenu, string variantName, string groupName,
			bool isMegaKingBox, bool isMainGroup = false)
		{
			var addOnList = new List<AddOnReference>();

			var itemAddOns = StandardMealSideAddOns(comboMealItems, variantName, groupName, isMegaKingBox, isMainGroup) ?? new List<Addon>();
			itemAddOns.ForEach(option => addOptionToMenu(option));
			addOnList.AddRange(itemAddOns.Select(x => new MrD.Menu.AddOnReference(x)));

			return addOnList;
		}

		private List<MrD.Menu.Addon> StandardMealSideAddOns(List<ComboMealItems> comboMealItems, string variantName, string groupName, bool isMegaKingBox, bool isMainGroup = false)
		{
			List<MrD.Menu.Addon> addons = new List<Addon>();

			var mediumSides = comboMealItems?.Where(item => _settings.MediumSides.Any(side => item.MenuItemName == side)) ?? new List<ComboMealItems>();
			var largeSides = comboMealItems?.Except(mediumSides);

			var name = variantName == TSConstants.Medium || variantName == TSConstants.Large
			? $"{variantName} {TSConstants.Sides}"
			: comboMealItems?.Count == 1
			? comboMealItems.FirstOrDefault()?.MenuItemName
			: groupName;

			MrD.Menu.Addon addonGroup = new Addon()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = name,
				maximum_select = 1,
				minimum_select = 1,
				sku = "No Sku",
				label = $"Choose Your {name}",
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
					price = item.IsDefaultKingSizeComboItems || isMegaKingBox
					? 0
					: defaultItem?.ComboPrices is null 
					? (float)(item?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
					: (float)(item.ComboPrices?.FirstOrDefault()?.Price - defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
				});
			}

			addons.Add(addonGroup);

			return addons;
		}

		private List<string> GetFilteredItems(string variantSize)
		{
			return variantSize == TSConstants.Medium
				? _settings.MediumSides
				: variantSize == TSConstants.Large
				? _settings.LargeSides
				: new List<string>();
		}

		private MrD.Menu.Section GenerateAddonSection(List<ComboMealItems> comboMealItems, string variantKey, Dictionary<string, int> variantIdDictionary, MrDMenu mrDMenu,
			string groupName, bool isMegaKingBox, ref bool addonSectionCreated)
		{
			var addonSection = new MrD.Menu.Section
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
				var price = item.IsDefaultKingSizeComboItems || isMegaKingBox
				? 0
				: defaultItem?.ComboPrices is null
				? (float)(item?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
				: (float)(item.ComboPrices?.FirstOrDefault()?.Price - defaultItem.ComboPrices?.FirstOrDefault()?.Price ?? 0);
				variantIdDictionary.TryAdd(item.MenuRefId, variantID);
				return new Item
				{
					name = item.MenuItemName,
					id = _uniqueNumberGenerator.NextSet(),
					sku = _uniqueNumberGenerator.NextSet().ToString(),
					visible = true,
					variants = new List<MrD.Menu.MrDVariant>
					{
						new MrD.Menu.MrDVariant
						{
							name = item.MenuItemName,
							id = variantID,
							price = price,
							sku = item?.MenuRefId,
							options = CreateSideAddOnVariantOption(item.CondimentsGroups, (m) => mrDMenu.options.Add(m)),
							visible = false
						}
					}
				};
			}));

			addonSectionCreated = true;

			mrDMenu.addons.LastOrDefault()?.items.ForEach(item =>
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

		private List<MrD.Menu.OptionReference> CreateSideAddOnVariantOption(CondimentsGroups condimentGroups, Action<MrD.Menu.Option> addOptionToMenu)
		{
			var optionList = new List<MrD.Menu.OptionReference>();
			var sideItemOptions = condimentGroups.Condiments.Any() ? SideItemOptions(condimentGroups) : new List<Option>();
			sideItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(sideItemOptions.Select(x => new MrD.Menu.OptionReference(x)));
			return optionList;
		}

		private List<Option> SideItemOptions(CondimentsGroups condimentGroups)
		{
			List<Option> options = new List<Option>();

			foreach (var condiments in condimentGroups.Condiments)
			{

				MrD.Menu.Option option = new MrD.Menu.Option()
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
							price = condimentItem.Prices.Any() ? (float)(condimentItem?.Prices?.FirstOrDefault()?.Price ?? 0) : (float)0.00,
						});
					}

				}
				options.Add(option);
			}

			return options;
		}

		public IMrDVariantBuilder ConfigureVariantPrice(TSComboMeals comboMeal, string variantSize)
		{
			if(comboMeal.IsKingSizeCmb)
			{
				foreach (var item in comboMeal.ComboGroups)
				{
					var defaultItem = GetLowestDefaultItem(item?.ComboMealItems ?? new List<ComboMealItems>());

					defaultItem = defaultItem?.ComboPrices is null
						? item?.ComboMealItems.FirstOrDefault(x => x.IsDefaultKingSizeComboItems)
						: defaultItem;

					_variant.price += (float)(defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);
				}

				return this;
			}

			if(comboMeal.IsMegaKingBox)
			{
				foreach (var comboMealItem in comboMeal.ComboGroups.SelectMany(group => group.ComboMealItems))
				{
					_variant.price += (float)(comboMealItem.ComboPrices.FirstOrDefault()?.Price ?? 0.00m);
				}

				return this;
			}

			var mainItemPrice = (float)(comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price ?? 0);
			var sides = GetMealSides(comboMeal.ComboGroups ?? new List<ComboGroups>(), variantSize);
			var drinks = GetMealDrinks(comboMeal.ComboGroups ?? new List<ComboGroups>(), variantSize);

			var defaultSide = GetLowestDefaultItem(sides ?? new List<ComboMealItems>());
			var defaultDrink = GetLowestDefaultItem(drinks ?? new List<ComboMealItems>());


			_variant.price = variantSize switch
			{
				TSConstants.Only => mainItemPrice,
				TSConstants.MediumMeal or TSConstants.LargeMeal or TSConstants.StandaloneMeal => mainItemPrice
												+ (float)(defaultSide.ComboPrices?.FirstOrDefault()?.Price ?? 0)
												+ (float)(defaultDrink.ComboPrices?.FirstOrDefault()?.Price ?? 0)
			};

			return this;
		}

		public IMrDVariantBuilder ConfigureVariantPrice(string variantSize, ComboGroups alacarteItem, List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!)
		{
			var mainItemPrice = (float)(alacarteItem?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price ?? 0);

			var defaultSide = variantSize != TSConstants.Only ? GetLowestDefaultItem(sides ?? new List<ComboMealItems>()) : new ComboMealItems();
			var defaultDrink = variantSize != TSConstants.Only ? GetLowestDefaultItem(drinks ?? new List<ComboMealItems>()) : new ComboMealItems();

			_variant.price = variantSize switch
			{
				TSConstants.Only => mainItemPrice,
				TSConstants.MediumMeal or TSConstants.LargeMeal => mainItemPrice
												+ (float)(defaultSide.ComboPrices?.FirstOrDefault()?.Price ?? 0)
												+ (float)(defaultDrink.ComboPrices?.FirstOrDefault()?.Price ?? 0)
			};

			return this;
		}

		private static List<ComboMealItems>? GetMealDrinks(List<ComboGroups> comboGroups, string variantSize)
		{
			return variantSize == TSConstants.MediumMeal
				? comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks))?.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList()
				: variantSize == TSConstants.LargeMeal
				? comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks))?.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList()
				?? new List<ComboMealItems>()
				: comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Drinks))?.ComboMealItems.ToList();
		}

		private static List<ComboMealItems>? GetMealSides(List<ComboGroups> comboGroups, string variantSize)
		{
			return variantSize == TSConstants.MediumMeal
				? comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides))?.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Large)).ToList()
				: variantSize == TSConstants.LargeMeal
				? comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides))?.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Medium)).ToList()
				?? new List<ComboMealItems>()
				: comboGroups?.FirstOrDefault(group => group.Name.Contains(TSConstants.Sides)
				|| group.Name.Contains(TSConstants.FriesSmall))?.ComboMealItems.ToList();
		}

		public IMrDVariantBuilder ConfigureMainItem(TSComboMeals comboMeal)
		{
			_variant = new MrD.Menu.MrDVariant
			{
				name = comboMeal.Name,
				id = _uniqueNumberGenerator.NextSet(),
				sku = comboMeal.ComboMealId.ToString()
			};
			return this;
		}

		public IMrDVariantBuilder ConfigureOutlierItems(ComboGroups comboGroup)
		{

			_variant = new MrD.Menu.MrDVariant
			{
				name = comboGroup?.Name,
				id = _uniqueNumberGenerator.NextSet(),
				sku = $"{comboGroup?.MenuItemId} : {comboGroup?.Prices?.Price}",
				price = (float)(comboGroup?.Prices?.Price ?? 0)
			};
			
			return this;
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

		public MrD.Menu.MrDVariant BuildVariant() => _variant;
	}
}
