using Common;
using Microsoft.Extensions.Options;
using MrD.Menu;
using PoS.TransactionServices.DTO;
using Utilities.Helpers;
using Utilities.Interfaces;
using Section = MrD.Menu.Section;


namespace Utilities.MenuGenerators.MrD
{
	public class MrDVariantBuilder : IMrDVariantBuilder
	{
		private MrDVariant _variant = new();
		private List<AddOnReference> _addons = new();
		private UniqueId _uniqueNumberGenerator = new();
		private readonly MenuGenerationSettings _settings;

		public MrDVariantBuilder(IOptions<MenuGenerationSettings> settings)
		{
			_settings = settings.Value;
		}

		public IMrDVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string comboMealId, string variantSize = default!)
		{
			var variantName = !string.IsNullOrEmpty(variantSize) ? $"{comboGroup?.ComboMealItems?.FirstOrDefault()?.MenuItemName} {variantSize}" : comboGroup.Name;
			var comboMealItem = comboGroup?.ComboMealItems?.FirstOrDefault();
			_variant = new MrDVariant
			{
				name = variantName,
				id = _uniqueNumberGenerator.NextSet(),
				sku = variantSize == TSConstants.Only
				? $"{comboMealItem?.MenuRefId} : {comboMealItem?.AlaCarteItemPrices?.FirstOrDefault()?.Price ?? comboMealItem?.ComboPrices.FirstOrDefault()?.Price}"
				: $"{comboMealId} - {comboMealItem?.MenuRefId} : {comboMealItem?.ComboPrices.FirstOrDefault()?.Price}"
			};

			return this;
		}

		public IMrDVariantBuilder ConfigureAddons(ComboGroups comboGroup, string variantSize, ref bool addonSectionCreated, List<AddOnReference> addons, MrDMenu mrDMenu, bool isStandardMeal = false,
			bool isMainGroup = false, bool isConfigureStandardAddons = false)
		{
			if (comboGroup is not null)
			{
				var addonSections = new List<Section>();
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
					else if (!isStandardMeal)
					{
						sectionAddons = CreateAddons(comboGroup, mrDMenu, isMainGroup, ref addonSectionCreated, addonSections, variantIdDictionary, comboGroup.ComboMealItems);
						addons.AddRange(sectionAddons);
					}
				}

				if(!isConfigureStandardAddons)
					_variant.addons.AddRange(sectionAddons);
			}

			return this;
		}

		private List<AddOnReference> CreateAddons(ComboGroups comboGroup, MrDMenu mrDMenu, bool isMainGroup, ref bool addonSectionCreated, List<Section> addonSections, Dictionary<string, int> variantIdDictionary,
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

		public IMrDVariantBuilder ConfigureOptions(ComboGroups comboGroup, List<ComboMealItems> comboMealItems, MrDMenu mrDMenu, string variantSize, bool isChickenOnBone,
			bool isMainGroup)
		{
			if(comboMealItems is not null || comboGroup is not null)
				_variant.options.AddRange(CreateVariantOptions(comboGroup, comboMealItems, variantSize, (m) => mrDMenu.options.Add(m), isChickenOnBone, isMainGroup));

			return this;
		}

		private List<OptionReference> CreateVariantOptions(ComboGroups comboGroups, List<ComboMealItems> comboMealItems, string variantSize,
			Action<Option> addOptionToMenu, bool isChickenOnBone = false, bool isMainGroup = false)
		{
			var optionList = new List<OptionReference>();
			if (comboGroups is not null)
			{
				if (comboGroups.ComboMealItems.Any(item => !item.CondimentsGroups.Condiments.Any()) && !comboGroups.IsMainGroup
					|| (comboGroups.IsMegaKingBox && comboGroups.IsMainGroup) || isChickenOnBone)
				{
					var options = ConfigureOptions(comboGroups, comboMealItems, variantSize, isChickenOnBone, isMainGroup) ?? new List<Option>();
					options.ForEach(option => addOptionToMenu(option));
					optionList.AddRange(options.Select(x => new OptionReference(x)));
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

		private List<Option> ConfigureOptions(ComboGroups comboGroups, List<ComboMealItems> comboMealItems, string variantSize, bool isChickenOnBone, bool isMainGroup)
		{
			var options = new List<Option>();
			var optionName = variantSize == TSConstants.StandaloneMeal
				? comboGroups?.Name
				: $"Standard Drinks {variantSize}";

			var option = new Option()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = optionName,
				maximum_select = 1,
				minimum_select = 1,
				sku = _uniqueNumberGenerator.NextSet().ToString(),
				label = $"Choose Your {comboGroups?.Name}"
			};

			var defaultItem = GetLowestDefaultItem(comboMealItems);
			var defaultPrice = (float)(defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);

			foreach (var item in comboMealItems)
			{
				option.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.NextSet(),
					name = item?.MenuItemName,
					sku = (comboGroups.IsMainGroup && comboGroups.IsMegaKingBox) || (isMainGroup && isChickenOnBone)
					? $"{item?.MenuRefId}{Constants.MainItemIdentifier} : {item?.ComboPrices.FirstOrDefault()?.Price}"
					: $"{item?.MenuRefId} : {item?.ComboPrices.FirstOrDefault()?.Price ?? 0}",
					price = (float)((item?.ComboPrices?.FirstOrDefault()?.Price ?? 0m) - (decimal)defaultPrice) < 0 || comboGroups.IsMegaKingBox
					? 0.00F
					: comboGroups.IsSocks
					? (float)(item?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
					: (float)(item?.ComboPrices?.FirstOrDefault()?.Price ?? 0) - defaultPrice,
				});
			}

			options.Add(option);

			return options;
		}

		private List<Option> ConfigureCondimentOptions(ComboGroups comboGroups)
		{
			var options = new List<Option>();

			if (!comboGroups.ComboMealItems.Any())
			{
				foreach (var condiment in comboGroups?.CondimentGroups?.Condiments ?? new List<Condiments>())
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

		private void PopulateCondimentOptions(List<Option> options, Condiments condiment)
		{
		var condimentOption = new Option()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = condiment.Name,
				maximum_select = condiment.MaximumCount > 0 
					? condiment.MaximumCount 
					: condiment.CondimentRefItems.Count(),
				minimum_select = condiment.MinimumCount,
				sku = _uniqueNumberGenerator.NextSet().ToString(),
				label = condiment.Name
			};

			foreach (var condimentItem in condiment.CondimentRefItems)
			{
				if (condimentItem.Prices is not null)
				{
					condimentOption.items.Add(new Item()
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
			addOnList.AddRange(itemAddOns.Select(x => new AddOnReference(x)));

			return addOnList;
		}

		private List<Addon> StandardMealSideAddOns(List<ComboMealItems> comboMealItems, string variantName, string groupName, bool isMegaKingBox, bool isMainGroup = false)
		{
			List<Addon> addons = new List<Addon>();

			var mediumSides = comboMealItems?.Where(item => _settings.MediumSides.Any(side => item.MenuItemName == side)) ?? new List<ComboMealItems>();
			var largeSides = comboMealItems?.Except(mediumSides);

			var name = variantName == TSConstants.Medium || variantName == TSConstants.Large
			? $"{variantName} {TSConstants.Sides}"
			: comboMealItems?.Count == 1
			? comboMealItems.FirstOrDefault()?.MenuItemName
			: groupName;

			Addon addonGroup = new Addon()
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
					price = item.IsDefaultKingSizeComboItems || isMegaKingBox || item.MenuRefId == TSConstants.DippingSauce
					? 0
					: defaultItem?.ComboPrices is null
					? (float)(item?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
					: (float)(item.ComboPrices?.FirstOrDefault()?.Price - defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0)
				});
			}

			addons.Add(addonGroup);

			return addons;
		}

		private Section GenerateAddonSection(List<ComboMealItems> comboMealItems, string variantKey, Dictionary<string, int> variantIdDictionary, MrDMenu mrDMenu,
			string groupName, bool isMegaKingBox, ref bool addonSectionCreated)
		{
			var addonSection = new Section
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
				var price = item.IsDefaultKingSizeComboItems || isMegaKingBox || item.MenuRefId == TSConstants.DippingSauce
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
					variants = new List<MrDVariant>
					{
						new MrDVariant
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

		private List<OptionReference> CreateSideAddOnVariantOption(CondimentsGroups condimentGroups, Action<Option> addOptionToMenu)
		{
			var optionList = new List<OptionReference>();
			var sideItemOptions = condimentGroups.Condiments.Any() ? SideItemOptions(condimentGroups) : new List<Option>();
			sideItemOptions.ForEach(option => addOptionToMenu(option));
			optionList.AddRange(sideItemOptions.Select(x => new OptionReference(x)));
			return optionList;
		}

		private List<Option> SideItemOptions(CondimentsGroups condimentGroups)
		{
			var options = new List<Option>();

			foreach (var condiments in condimentGroups.Condiments)
			{

			var option = new Option()
			{
				id = _uniqueNumberGenerator.NextSet(),
				name = condiments.Name,
				maximum_select = condiments.MaximumCount > 0 
					? condiments.MaximumCount 
					: condiments.CondimentRefItems.Count(),
				minimum_select = condiments.MinimumCount,
				sku = _uniqueNumberGenerator.NextSet().ToString(),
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
			if (comboMeal.IsKingSizeCmb || comboMeal.IsChickenOnBone)
			{
				foreach (var item in comboMeal.ComboGroups)
				{
					var defaultItem = GetLowestDefaultItem(item?.ComboMealItems ?? new List<ComboMealItems>());

					defaultItem = defaultItem?.ComboPrices is null
						? item?.ComboMealItems.FirstOrDefault(x => x.IsDefaultKingSizeComboItems || x.MenuRefId == TSConstants.DippingSauce)
						: defaultItem;

					_variant.price += (float)(defaultItem?.ComboPrices?.FirstOrDefault()?.Price ?? 0);
				}

				return this;
			}

			if (comboMeal.IsMegaKingBox)
			{
				foreach (var comboMealItem in comboMeal.ComboGroups.SelectMany(group => group.ComboMealItems))
				{
					_variant.price += (float)(comboMealItem.ComboPrices.FirstOrDefault()?.Price ?? 0.00m);
				}

				return this;
			}

			var mainItemPrice = variantSize == TSConstants.Only 
				? (float)(comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.AlaCarteItemPrices?.FirstOrDefault()?.Price ?? 0)
				: (float)(comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price ?? 0);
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

			var defaultSide = variantSize != TSConstants.Only ? ComboMealHelper.GetLowestDefaultItem(sides ?? new List<ComboMealItems>()) : new ComboMealItems();
			var defaultDrink = variantSize != TSConstants.Only ? ComboMealHelper.GetLowestDefaultItem(drinks ?? new List<ComboMealItems>()) : new ComboMealItems();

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
			var comboMealId = comboMeal.ComboMealId == 0
				? comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealId.ToString()
				: comboMeal.ComboMealId.ToString();

			_variant = new MrDVariant
			{
				name = comboMeal.Name,
				id = _uniqueNumberGenerator.NextSet(),
				sku = comboMealId
			};
			return this;
		}

		public IMrDVariantBuilder ConfigureOutlierItems(ComboGroups comboGroup)
		{

			_variant = new MrDVariant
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
			return ComboMealHelper.GetLowestDefaultItem(comboMealItems);
		}

		public MrDVariant BuildVariant() => _variant;
	}
}
