using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities.Helpers;
using Utilities.Interfaces;

namespace Utilities.MenuGenerators.UberEats
{
	public class UberVariantBuilder : IUberVariantBuilder
	{
		private UberEatsVariant _variant = new();
		private int _menuItemId = 1;


		public IUberVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string variantSize, string comboMealId)
		{
			_variant = new UberEatsVariant();
			var comboMealItem = comboGroup?.ComboMealItems?.FirstOrDefault();
			_variant.Item = new Item
			{
				id = $"{comboGroup?.Name}_{variantSize}_{_menuItemId++}",
				title = new Title().CreateTitle($"{comboMealItem?.MenuItemName} {variantSize}"),
				external_data = variantSize == TSConstants.Only ?
				$"{comboMealItem?.MenuRefId ?? comboGroup?.MenuItemId} : {comboMealItem?.AlaCarteItemPrices?.FirstOrDefault()?.FormattedPrice ?? comboGroup?.Prices?.FormattedPrice}"
				: $"{comboMealId} - {comboMealItem?.MenuRefId} : {comboMealItem?.ComboPrices?.FirstOrDefault()?.FormattedPrice}",
			};

			return this;
		}

		public IUberVariantBuilder ConfigureCondiments(string comboMealName, List<ComboMealItems> comboMealItems, bool isPromoMeal)
		{
			var condimentGroups = comboMealItems
					.Where(HasCondiments)
					.SelectMany(item => GetCondimentGroups(item, isPromoMeal)
						.Where(HasRefItems))
					.ToList();

			foreach (var condimentGroup in condimentGroups.OrderByDescending(condiment => condiment.CondimentGroupRefId))
			{
				var variantModifierItems = condimentGroup.CondimentRefItems.Where(name => !string.IsNullOrEmpty(name.Name))
					.Select(condimentItem => new Item
					{
						id = $"{comboMealName}_{condimentItem.Name}_{_menuItemId++}",
						title = new Title().CreateTitle(condimentItem.Name ?? "Empty"),
						external_data = $"{condimentItem.CondimentId} - {Constants.Condiment} : {condimentItem.Prices.FirstOrDefault()?.FormattedPrice ?? 0}",
						price_info = new Price_Info
						{
							price = (int)Math.Round(condimentItem.Prices.FirstOrDefault()?.PriceInRandsAndCents ?? 0)
						},
						quantity_info = new Quantity_Info
						{
							quantity = new QuantityConstraint
							{
								min_permitted = condimentGroup.MinimumCount,
								max_permitted = condimentGroup.CondimentRefItems.Count()
							}
						}
					}).ToList();

				_variant.ModifierItems.AddRange(variantModifierItems);

				CreateModifierGroup(comboMealName, condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.CondimentRefItems.Count(), variantModifierItems);
			}

			return this;
		}

		private static bool HasCondiments(ComboMealItems item) =>
				item.CondimentsGroups?.Condiments?.Any() == true;

		private static bool HasRefItems(Condiments condiment) =>
			condiment.CondimentRefItems?.Any() == true;

		private List<Condiments> GetCondimentGroups(ComboMealItems item, bool isPromoMeal) =>
			isPromoMeal
			? item.CondimentsGroups?.Condiments?.Where(condiment => condiment.IsPromoCondiment).ToList() ?? new()
			: item.CondimentsGroups?.Condiments.ToList() ?? new();

		public void CreateModifierGroup(string comboMealName, string groupName, int groupMin, int groupMax,
			List<Item> variantModifierItems = default!, bool isSideCondiment = false)
		{
			var modifierGroup = new Modifier_Groups()
			{
				id = $"{comboMealName}_{groupName}_{_menuItemId++}",
				title = new Title().CreateTitle(groupName),
				quantity_info = new Quantity_Info1()
				{
					quantity = new Quantity1()
					{
						min_permitted = groupMin,
						max_permitted = groupMax
					}
				},
				modifier_options = variantModifierItems is null ? null : variantModifierItems.AsModifierOptions().ToList(),
				IsSideModifierGroup = isSideCondiment
			};

			_variant.ModifierGroups.Add(modifierGroup);
		}

		public IUberVariantBuilder ConfigureSides(string mealName, List<ComboMealItems> comboMealItems, bool isPromoMeal = false)
		{
			var defaultItem = ComboMealHelper.GetLowestDefaultItem(comboMealItems);
			var defaultPrice = ComboMealHelper.GetDefaultPrice(defaultItem);

			var variantModifierItems = comboMealItems
				.Where(item => isPromoMeal ? defaultItem?.MenuItemName == item.MenuItemName : !string.IsNullOrEmpty(item.MenuItemName))
				.Select(side => new Item
				{
					id = $"{mealName}_{TSConstants.Sides}_{side.MenuItemName}_{_menuItemId++}",
					title = new Title().CreateTitle(side.MenuItemName),
					external_data = $"{side.MenuRefId} : {side.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = (int)Math.Round((double)(side.ComboPrices.FirstOrDefault()?.PriceInRandsAndCents ?? 0) - (double)defaultPrice)
					}
				}).ToList();

			_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(mealName, TSConstants.Sides, 1, 1, variantModifierItems);

			return this;
		}

		public IUberVariantBuilder ConfigureSideCondiments(string comboMealName, List<ComboMealItems> comboMealItems, string comboGroupName)
		{
			var condimentGroups = comboMealItems.FirstOrDefault(item => item.CondimentsGroups.Condiments is not null && item.CondimentsGroups.Condiments.Any())
				?.CondimentsGroups.Condiments.Where(condiment => condiment.CondimentRefItems is not null && condiment.CondimentRefItems.Any()).ToList()
				?? new List<Condiments>();
			var isSideCondiment = true;

			foreach (var condimentGroup in condimentGroups)
			{
				var variantModifierItems = condimentGroup.CondimentRefItems.Where(name => !string.IsNullOrEmpty(name.Name))
					.Select(condimentItem => new Item
					{
						id = $"{comboMealName}_{condimentItem.Name}_{_menuItemId++}",
						title = new Title().CreateTitle(condimentItem.Name ?? "Empty"),
						external_data = $"{condimentItem.CondimentId} - {Constants.Condiment} : {condimentItem.Prices.FirstOrDefault()?.FormattedPrice ?? 0}",
						price_info = new Price_Info
						{
							price = (int)Math.Round(condimentItem.Prices.FirstOrDefault()?.PriceInRandsAndCents ?? 0)
						}
					}).ToList();

				_variant.ModifierItems?.AddRange(variantModifierItems);

				CreateModifierGroup(comboMealName, condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.CondimentRefItems.Count(), variantModifierItems, isSideCondiment);

				var condimentModifierGroup = _variant.ModifierGroups.LastOrDefault(x => x.title.translations.FirstOrDefault().Value == condimentGroup?.Name);

				if (condimentModifierGroup is not null)
				{
					foreach (var item in comboMealItems.Where(item => item.CondimentsGroups.Condiments.Any()))
					{
						_variant.ModifierItems?.LastOrDefault(modifier =>
							modifier.title?.translations?.FirstOrDefault().Value == item.MenuItemName)
							?.modifier_group_ids.ids.Add(condimentModifierGroup.id);
					}
				}
			}


			return this;
		}

		public IUberVariantBuilder ConfigureOutlierCondiments(TSComboMeals outlierMeal, ComboGroups comboGroup)
		{
			if (comboGroup?.CondimentGroups?.Condiments.Any() == true && comboGroup?.CondimentGroups?.Condiments is not null)
			{
				foreach (var condimentGroup in comboGroup?.CondimentGroups?.Condiments ?? new List<Condiments>())
				{
					var variantModifierItems = condimentGroup?.CondimentRefItems.Where(name => !string.IsNullOrEmpty(name.Name))
						.Select(condimentItem => new Item
						{
							id = $"{outlierMeal.Name}_{condimentItem.Name}_{_menuItemId++}",
							title = new Title().CreateTitle(condimentItem.Name ?? "Empty"),
							external_data = $"{condimentItem.CondimentId} - {Constants.Condiment} : {condimentItem.Prices.FirstOrDefault()?.FormattedPrice ?? 0}",
							price_info = new Price_Info
							{
								price = (int)Math.Round(condimentItem.Prices.FirstOrDefault()?.PriceInRandsAndCents ?? 0)
							}
						}).ToList();

					_variant.ModifierItems?.AddRange(variantModifierItems);

					CreateModifierGroup(outlierMeal.Name, condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.CondimentRefItems.Count(), variantModifierItems);
				}
			}

			return this;
		}

		public IUberVariantBuilder ConfigureDrinks(string mealName, List<ComboMealItems> comboMealItems, string drinkSize, bool isPromoMeal = false, bool petBottleStore = false)
		{
			var defaultItem = GetLowestDefaultItem(comboMealItems ?? new List<ComboMealItems>());
			var defaultPrice = defaultItem?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0;

			var variantModifierItems = comboMealItems?
				.Select(drink => new Item
				{
					id = $"{mealName}_{TSConstants.Drinks}_{drink.MenuItemName}_{_menuItemId++}",
					title = new Title().CreateTitle(drink.MenuItemName),
					external_data = $"{drink.MenuRefId} : {drink.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = drink.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents < defaultPrice
						? 0
						: (int)Math.Round((drink?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0) - (double)defaultPrice)
					}
				}).ToList();

			_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(mealName, TSConstants.Drinks, 1, 1, variantModifierItems);

			return this;
		}

		public IUberVariantBuilder ConfigureMiscellaneousItem(string mealName, List<ComboMealItems> comboMealItems)
		{
			if (comboMealItems is not null)
			{
				var defaultItem = GetLowestDefaultItem(comboMealItems ?? new List<ComboMealItems>());
				var defaultPrice = defaultItem?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0;

				var variantModifierItems = comboMealItems?
					.Select(item => new Item
					{
						id = $"{mealName}_{TSConstants.MiscellaneousItem}_{item.MenuItemName}_{_menuItemId++}",
						title = new Title().CreateTitle(item.MenuItemName),
						external_data = $"{item.MenuRefId} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}",
						price_info = new Price_Info
						{
							price = (int)item.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents
						}
					}).ToList();

				_variant.ModifierItems.AddRange(variantModifierItems);

				CreateModifierGroup(mealName, comboMealItems?.FirstOrDefault()?.MenuItemName ?? string.Empty, 1, 1, variantModifierItems);

				return this;
			}
			return this;
		}

		public IUberVariantBuilder AddModifierGroupsToVariant(bool isSideAndDip = false)
		{
			_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups
				.Where(group =>
					group.IsMandatoryModifierGroup || group.quantity_info.quantity.min_permitted == 1).Select(x => x.id));

			if (isSideAndDip)
			{
				foreach (var modifierGroup in _variant.ModifierGroups)
				{
					var id = modifierGroup.id?.Split("_")[1] ?? string.Empty;

					if (!_variant.Item?.modifier_group_ids?.ids?.Any(groupid => groupid.Contains(id)) == true && !modifierGroup.IsSideModifierGroup)
					{
						_variant.Item?.modifier_group_ids?.ids?.Add(modifierGroup.id);
					}

				}

			}

			return this;
		}

		public IUberVariantBuilder ConfigureVariantPrice(List<ComboGroups> comboGroups, int mainItemPrice, string variantSize)
		{
			decimal? price = 0;
			foreach (var group in comboGroups.Where(group => !group.IsSocks))
			{
				if (group.IsMainGroup)
				{
					price = variantSize == TSConstants.Only ?
						Math.Truncate((decimal?)group?.ComboMealItems?.FirstOrDefault()?.AlaCarteItemPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0m)
						: Math.Truncate((decimal?)group?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0m);
					price = variantSize == TSConstants.Only ? price - mainItemPrice : price;

				}

				if (variantSize != TSConstants.Only)
				{
					var variantDefaultItems = variantSize == TSConstants.Medium || variantSize == TSConstants.StandaloneMeal
						? group?.ComboMealItems?.Where(item => !item.MenuItemName.Contains(TSConstants.Large))
						: group?.ComboMealItems?.Where(item => !item.MenuItemName.Contains(TSConstants.Medium));

					var defaultItem = GetLowestDefaultItem(variantDefaultItems?.ToList() ?? new List<ComboMealItems>());
					if (defaultItem?.ComboPrices is not null && !group.IsMainGroup)
					{
						price += Math.Truncate((decimal?)defaultItem?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0m);
					}
				}
			}

			_variant.Item.price_info = new Price_Info
			{
				price = variantSize == TSConstants.Only ? (int)Math.Truncate((decimal)price)
				: variantSize == TSConstants.Large
				? (int)Math.Truncate((decimal)price - mainItemPrice)
				: 0
			};

			return this;
		}

		public IUberVariantBuilder ConfigureGroupedVariantPrice(ComboMealItems alacarteItem, int mainItemPrice, string variantSize,
			List<ComboMealItems> sides = default!, List<ComboMealItems> drinks = default!)
		{
			decimal? price = 0;

			price += (decimal?)alacarteItem.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents;

			if (variantSize != TSConstants.Only)
			{
				var defaultSide = GetLowestDefaultItem(sides);
				price += (decimal?)defaultSide?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents;

				var defaultDrink = GetLowestDefaultItem(drinks);
				price += (decimal?)defaultDrink?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents;
			}

			_variant.Item.price_info = new Price_Info
			{
				price = (int)Math.Truncate((price ?? 0) - mainItemPrice)
			};

			return this;
		}

		public IUberVariantBuilder CreateStandaloneMainItem(TSComboMeals comboMeal, List<ComboMealItems> comboMealItems)
		{
			_variant = new UberEatsVariant();

			var comboMealId = comboMeal.ComboMealId == 0
				? int.Parse(comboMeal.ComboGroups?.FirstOrDefault()?.ComboMealId)
				: comboMeal.ComboMealId;

			var mainItem = comboMealItems?.FirstOrDefault() ?? new ComboMealItems();

			_variant.Item = new Item
			{
				id = $"{comboMeal.Name}_{_menuItemId++}",
				title = new Title().CreateTitle(comboMeal.Name),
				external_data = $"{comboMealId} - {mainItem.MenuRefId} : {mainItem?.ComboPrices?.FirstOrDefault()?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = 0
				}
			};
			return this;
		}

		public IUberVariantBuilder ConfigureComboGroups(List<ComboMealItems> comboMealItems, string groupName, bool isMainGroup, string comboName,
			bool petBottleStore)
		{
			var defaultItem = GetLowestDefaultItem(comboMealItems ?? new List<ComboMealItems>());
			var defaultPrice = defaultItem?.ComboPrices is null ? 0
				: defaultItem?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents;

			var variantModifierItems = comboMealItems?.Where(item => !petBottleStore
					? !item.MenuItemName.Contains("500ml")
					: !string.IsNullOrEmpty(item.MenuItemName)).Select(item => new Item
					{
						id = $"{comboName}_{groupName}_{item.MenuItemName}_{_menuItemId++}",
						title = new Title().CreateTitle(item.MenuItemName),
						external_data = item.IsDefaultKingSizeComboItems && isMainGroup || comboName == TSConstants.MegaKingBox && isMainGroup
						? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}"
						: $"{item.MenuRefId} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}",
						price_info = new Price_Info
						{
							price = item.IsDefaultKingSizeComboItems || comboName == TSConstants.MegaKingBox || groupName == "KVM Dip Pot"
							? 0
							: (int)Math.Round((double)(item.ComboPrices.FirstOrDefault()?.PriceInRandsAndCents ?? 0) - (double)(defaultPrice ?? 0))
						}
					}).ToList();

			_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(comboName, groupName, 1, 1, variantModifierItems);

			return this;
		}

		public IUberVariantBuilder ConfigureOutlierItems(TSComboMeals comboMeal, ComboGroups comboGroup, int mainItemPrice)
		{
			_variant = new UberEatsVariant();

			var defaultPrice = comboMeal?.ComboGroups.FirstOrDefault(combo => combo.Name.Contains(TSConstants.Medium))?.Prices.PriceInRandsAndCents ??
				comboMeal?.ComboGroups?.FirstOrDefault()?.Prices?.PriceInRandsAndCents;
			_variant.Item = new Item
			{
				id = $"{comboMeal?.Name}_{comboGroup.Name}_{_menuItemId++}",
				title = new Title().CreateTitle(comboGroup.Name ?? "Empty"),
				external_data = $"{comboGroup.MenuItemId} : {comboGroup.Prices?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = (int)Math.Round((double)(comboGroup?.Prices?.PriceInRandsAndCents ?? 0) - mainItemPrice)
				}
			};

			if (!comboMeal.IsBreakfast)
			{
				CreateModifierGroup(comboMeal?.Name, comboGroup?.Name, 1, 1);
			}

			return this;
		}

		public IUberVariantBuilder AddStandaloneModifierGroups(bool isKingSizeCombo, bool isChickenOnBone)
		{
			if (!isKingSizeCombo && !isChickenOnBone)
			{
				_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups
				.Where(group => group.IsMandatoryModifierGroup || group.quantity_info.quantity.min_permitted == 1 && !group.IsAddonModifier)
				.Select(x => x.id));
			}
			else
			{
				_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups.Where(x => x.quantity_info.quantity.min_permitted == 1).Select(x => x.id));
			}

			return this;
		}

		public ComboMealItems GetLowestDefaultItem(List<ComboMealItems> comboMealItems)
		{
			return ComboMealHelper.GetLowestDefaultItem(comboMealItems);
		}

		public UberEatsVariant BuildVariant() => _variant;

	}
}
