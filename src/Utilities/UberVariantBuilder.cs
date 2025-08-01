using System.Security.AccessControl;
using Humanizer;
using PnP.Framework.Modernization.Functions;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using UberEats.Menu;
using Utilities.Services;
using static Utilities.Enums;

namespace Utilities
{
	internal class UberVariantBuilder : IUberVariantBuilder
	{
		private Variant _variant = new();
		private int _menuItemId = 1;


		public IUberVariantBuilder BuildAlacarteItem(ComboGroups comboGroup, string variantSize, int comboMealId)
		{
			_variant = new Variant();
			var comboMealItem = comboGroup?.ComboMealItems?.FirstOrDefault();
			_variant.Item = new Item
			{
				id = $"{comboGroup?.Name}_{variantSize}_{_menuItemId++}",
				title = new Title().CreateTitle($"{comboMealItem?.MenuItemName} {variantSize}" ?? "Empty"),
				external_data = variantSize == TSConstants.Only ?
				$"{comboMealItem?.MenuRefId ?? comboGroup?.MenuItemId} : {comboMealItem?.ComboPrices?.FirstOrDefault()?.FormattedPrice ?? comboGroup?.Prices?.FormattedPrice}"
				: $"{comboMealId} - {comboMealItem?.MenuRefId} : {comboMealItem?.ComboPrices?.FirstOrDefault()?.FormattedPrice}",
			};

			return this;
		}

		public IUberVariantBuilder ConfigureCondiments(string comboMealName, List<ComboMealItems> comboMealItems)
		{
			var condimentGroups = comboMealItems.Where(item => item.CondimentsGroups.Condiments is not null && item.CondimentsGroups.Condiments.Any())
				.SelectMany(item => item.CondimentsGroups.Condiments.Where(condiment => condiment.CondimentRefItems is not null && condiment.CondimentRefItems.Any()))
				.ToList();

			foreach (var condimentGroup in condimentGroups)
			{
				var variantModifierItems = condimentGroup.CondimentRefItems.Where(name => !string.IsNullOrEmpty(name.Name))
					.Select(condimentItem => new Item
					{
						id = $"{comboMealName}_{condimentItem.Name}_{_menuItemId++}",
						title = new Title().CreateTitle(condimentItem.Name ?? "Empty"),
						external_data = $"{condimentItem.CondimentId} - {Constants.Condiment} : {condimentItem.Prices.FirstOrDefault()?.FormattedPrice}",
						price_info = new Price_Info
						{
							price = (int)Math.Round(condimentItem.Prices.FirstOrDefault()?.PriceInRandsAndCents ?? 0)
						}
					}).ToList();

				_variant.ModifierItems.AddRange(variantModifierItems);

				CreateModifierGroup(comboMealName, condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.MaximumCount, variantModifierItems);
			}

			return this;
		}

		public void CreateModifierGroup(string comboMealName, string groupName, int groupMin, int groupMax,
			List<Item> variantModifierItems = default!)
		{
			var modifierGroup = new Modifier_Groups()
			{
				id = $"{comboMealName}_{groupName}_{_menuItemId++}",
				title = new Title().CreateTitle(groupName ?? "Empty"),
				quantity_info = new Quantity_Info1()
				{
					quantity = new Quantity1()
					{
						min_permitted = groupMin,
						max_permitted = groupMax
					}
				},
				modifier_options = variantModifierItems is null ? new List<Modifier_Options>() : variantModifierItems.AsModifierOptions().ToList()
			};

			_variant.ModifierGroups.Add(modifierGroup);
		}

		public IUberVariantBuilder ConfigureSides(string mealName, List<string> sides, ComboGroups comboGroup)
		{
			var defaultPrice = comboGroup.ComboMealItems
				.Where(item => sides.Any(side => side.Contains(item.MenuItemName)))
				.FirstOrDefault(item => item.IsDefault)?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0;

			var variantModifierItems = comboGroup.ComboMealItems
				.Where(item => sides.Any(side => side.Contains(item.MenuItemName)))
				.Select(side => new Item
				{
					id = $"{mealName}_{comboGroup.Name}_{side.MenuItemName}_{_menuItemId++}",
					title = new Title().CreateTitle(side.MenuItemName),
					external_data = $"{side.MenuRefId} : {side.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = (int)Math.Round((double)(side.ComboPrices.FirstOrDefault()?.PriceInRandsAndCents ?? 0) - ((double)defaultPrice))
					}
				}).ToList();

			_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(mealName, comboGroup.Name, 1, 1, variantModifierItems);

			return this;
		}

		public IUberVariantBuilder ConfigureSideCondiments(string comboMealName, List<ComboMealItems> comboMealItems, string comboGroupName)
		{
			var condimentGroups = comboMealItems.FirstOrDefault(item => item.CondimentsGroups.Condiments is not null && item.CondimentsGroups.Condiments.Any())
				?.CondimentsGroups.Condiments.Where(condiment => condiment.CondimentRefItems is not null && condiment.CondimentRefItems.Any()).ToList()
				?? new List<Condiments>();

			foreach (var condimentGroup in condimentGroups)
			{
				var variantModifierItems = condimentGroup.CondimentRefItems.Where(name => !string.IsNullOrEmpty(name.Name))
					.Select(condimentItem => new Item
					{
						id = $"{comboMealName}_{condimentItem.Name}_{_menuItemId++}",
						title = new Title().CreateTitle(condimentItem.Name ?? "Empty"),
						external_data = $"{condimentItem.CondimentId} - {Constants.Condiment} : {condimentItem.Prices.FirstOrDefault()?.FormattedPrice}",
						price_info = new Price_Info
						{
							price = (int)Math.Round(condimentItem.Prices.FirstOrDefault()?.PriceInRandsAndCents ?? 0)
						}
					}).ToList();

				_variant.ModifierItems?.AddRange(variantModifierItems);

				CreateModifierGroup(comboMealName, condimentGroup.Name, condimentGroup.MinimumCount, condimentGroup.MaximumCount, variantModifierItems);

				var condimentModifierGroup = _variant.ModifierGroups.LastOrDefault(x => x.title.translations.FirstOrDefault().Value == condimentGroup?.Name);

				if (condimentModifierGroup is not null)
				{
					foreach (var item in comboMealItems.Where(item => item.CondimentsGroups.Condiments.Any()))
					{
						_variant.ModifierItems?.LastOrDefault(modifier =>
							(modifier.title?.translations?.FirstOrDefault().Value == item.MenuItemName))
							?.modifier_group_ids.ids.Add(condimentModifierGroup.id);
					}
				}
			}


			return this;
		}

		public IUberVariantBuilder ConfigureDrinks(string mealName, string excludedvariantSize, ComboGroups comboGroup)
		{
			var defaultPrice = comboGroup?.ComboMealItems.Where(item => !item.MenuItemName.Contains(excludedvariantSize))
				.FirstOrDefault(item => item.IsDefault)?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0;

			var variantModifierItems = comboGroup?.ComboMealItems
				.Where(item => !item.MenuItemName.Contains(excludedvariantSize))
				.Select(drink => new Item
				{
					id = $"{mealName}_{comboGroup.Name}_{drink.MenuItemName}_{_menuItemId++}",
					title = new Title().CreateTitle(drink.MenuItemName ?? "Empty"),
					external_data = $"{drink.MenuRefId} : {drink.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = drink.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents < defaultPrice
						? 0
						: (int)Math.Round((drink.ComboPrices.FirstOrDefault()?.PriceInRandsAndCents ?? 0) - defaultPrice)
					}
				}).ToList();

			_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(mealName, comboGroup.Name, 1, 1, variantModifierItems);

			return this;
		}

		public IUberVariantBuilder AddModifierGroupsToVariant()
		{
			_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups
				.Where(group =>
					group.IsMandatoryModifierGroup ||
					(group.quantity_info.quantity.min_permitted == 1 &&
						 (
							group.title.TitleValue.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains("Toy", StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains("T-Shirt", StringComparison.OrdinalIgnoreCase)
						 )
					)
				).Select(x => x.id));

			return this;
		}

		public IUberVariantBuilder AddSidesModifierGroupsToVariant()
		{
			_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups
				.Select(x => x.id));

			return this;
		}

		public IUberVariantBuilder ConfigureVariantPrice(List<ComboGroups> comboGroups, int mainItemPrice, string variantSize)
		{
			decimal? price = 0;
			foreach(var group in comboGroups)
			{
				if(group.IsMainGroup)
				{
					price = Math.Truncate((decimal?)group?.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents ?? 0m);
					price = variantSize == TSConstants.Only ? price - mainItemPrice : price;

				}

				if(variantSize  != TSConstants.Only)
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

			if(variantSize != TSConstants.Only)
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

		public IUberVariantBuilder CreateStandaloneMainItem(ComboMeals1 comboMeal, List<ComboMealItems> comboMealItems)
		{
			_variant = new Variant();

			var mainItem = comboMealItems?.FirstOrDefault() ?? new ComboMealItems();
			var isNotKingSizeCmb = comboMeal.Tags.Any(tag => tag.Contains(TSConstants.KingJrMeals) 
			|| tag.Contains(MenuSections.KingValueMeals.Humanize())
			|| tag.Contains(MenuSections.Favourites.Humanize()));

			_variant.Item = new Item
				{
					id = $"{comboMeal.Name}_{_menuItemId++}",
					title = new Title().CreateTitle(comboMeal.Name ?? "Empty"),
					external_data = isNotKingSizeCmb 
					? $"{comboMeal.ComboMealId} - {mainItem.MenuRefId} : {mainItem?.ComboPrices?.FirstOrDefault()?.FormattedPrice}"
					: comboMeal.ComboMealId.ToString(),
					price_info = new Price_Info
					{
						price = 0
					}
				};
			return this;
		}

		public IUberVariantBuilder ConfigureComboGroups(List<ComboMealItems> comboMealItems, string groupName, string comboName)
		{
			var defaultItem = GetLowestDefaultItem(comboMealItems ?? new List<ComboMealItems>());
			var defaultPrice = defaultItem?.ComboPrices is null ? 0 : defaultItem?.ComboPrices?.FirstOrDefault()?.PriceInRandsAndCents;

			var variantModifierItems = comboMealItems?.Where(item => !string.IsNullOrEmpty(item.MenuItemName)).Select(item => new Item
				{
					id = $"{comboName}_{groupName}_{item.MenuItemName}_{_menuItemId++}",
					title = new Title().CreateTitle(item.MenuItemName ?? "Empty"),
					external_data = defaultPrice == 0 
					? $"{item.MenuRefId}{Constants.MainItemIdentifier} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}"
					: $"{item.MenuRefId} : {item.ComboPrices.FirstOrDefault()?.FormattedPrice}",
					price_info = new Price_Info
					{
						price = defaultPrice == 0
						? 0
						: (int)Math.Round((double)(item.ComboPrices.FirstOrDefault()?.PriceInRandsAndCents ?? 0) - (double)(defaultPrice ?? 0))
					}
				}).ToList();

			_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(comboName, groupName, 1, 1, variantModifierItems);

			return this;
		}

		public IUberVariantBuilder ConfigureOutlierItems(ComboMeals1 comboMeal, ComboGroups comboGroup)
		{
			_variant = new Variant();
			
			var defaultPrice = comboMeal?.ComboGroups.FirstOrDefault(combo => combo.Name.Contains(TSConstants.Medium))?.Prices.PriceInRandsAndCents ??
				comboMeal?.ComboGroups?.FirstOrDefault()?.Prices?.PriceInRandsAndCents;
			_variant.Item = new Item
			{
				id = $"{comboMeal?.Name}_{comboGroup.Name}_{_menuItemId++}",
				title = new Title().CreateTitle(comboGroup.Name ?? "Empty"),
				external_data = $"{comboGroup.MenuItemId} : {comboGroup.Prices?.FormattedPrice}",
				price_info = new Price_Info
				{
					price = (int)Math.Round((double)(comboGroup?.Prices?.PriceInRandsAndCents ?? 0) - (double)(defaultPrice))
				}
			};

				//var variantModifierItems = comboMeal?.ComboGroups?.Select(item => new Item
				//{
				//	id = $"{comboMeal.Name}_{item.Name}_{_menuItemId++}",
				//	title = new Title().CreateTitle(item.Name),
				//	external_data = $"{item.MenuItemId} : {item.Prices?.FormattedPrice}",
				//	price_info = new Price_Info
				//	{
				//		price = 0
				//	}
				//}).ToList();

				//_variant.ModifierItems.AddRange(variantModifierItems);

			CreateModifierGroup(comboMeal?.Name, comboGroup?.Name, 1, 1);
			
			return this;
		}

		public IUberVariantBuilder AddStandaloneModifierGroups(bool isNotKingSizeCombo)
		{
			if(isNotKingSizeCombo)
			{
				_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups
				.Where(group =>
					group.IsMandatoryModifierGroup ||
					(group.quantity_info.quantity.min_permitted == 1 &&
						 (
							group.title.TitleValue.Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains(TSConstants.FriesSmall, StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains("Toy", StringComparison.OrdinalIgnoreCase) ||
							group.title.TitleValue.Contains("T-Shirt", StringComparison.OrdinalIgnoreCase)
						 )
					)
				).Select(x => x.id));
			}
			else
			{
				_variant.Item.modifier_group_ids.ids.AddRange(_variant.ModifierGroups.Where(x => x.quantity_info.quantity.max_permitted == 1).Select(x => x.id));
			}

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

		public void OrderModifierGroups()
		{
			_variant.ModifierGroups = _variant.ModifierGroups.OrderBy(group => group.id.Split("_")[2]).ToList();
		}

		public Variant BuildVariant() => _variant;

	}
}
