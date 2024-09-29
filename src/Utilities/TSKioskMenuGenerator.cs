using System;
using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Kiosk.Menu;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Graph;
using MrD.Menu;
using Newtonsoft.Json;
using PoS;
using PoS.TransactionServices.DTO;
using TransactionServices;
using static Utilities.Enums;
using Options = Kiosk.Menu.Options;

namespace Utilities
{
	public class TSKioskMenuGenerator : TSMenuBase
	{

		private readonly MenuGenerationSettings _menuGenerationSettings;
		private readonly TransactionService _service;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private NewKioskMenu kioskMenu = new NewKioskMenu();

		public TSKioskMenuGenerator(ILogger<TSKioskMenuGenerator> logger, TransactionService transactionService, IOptions<MenuGenerationSettings> menuGenerationSettings) : base(logger, transactionService, menuGenerationSettings)
		{
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
		}


		public async Task<Result<string>> MenuGenerator(string storeId)
		{
			var signIn = new SignInHostedService(_service);
			await signIn.StartAsync(CancellationToken.None);

			var tsMenu = await GetTransactionServicesMenu(storeId, "701"); // Map StoreId in config to Store Idin MenuSumarry call

			if (tsMenu.IsFailure)
			{
				_logger.LogError($"Failed to retrieve menu:{tsMenu.Error}");
				return $"Failed to retrieve menu:{tsMenu.Error}";
			}

			PopulateKioskMenu(tsMenu.Value);

			var test = JsonConvert.SerializeObject(kioskMenu);
			System.IO.File.WriteAllText(@"C:\Users\Meggan.Diedericks\Desktop\Kiosk\TS-Output.json", test);
			return test;
		}

		private void PopulateKioskMenu(TSMenu tsMenu, string menuType = "test")
		{

			kioskMenu.name = $"{MenuName} - {menuType}";
			kioskMenu.menu_type = menuType;

			foreach (var section in tsMenu.Sections.Where(x => !TSConstants.KioskExcludedSections.Any(y => x.Title.Contains(y))))
			{
				kioskMenu.menus.Add(new Menu
				{
					name = section.StrippedTitle,
					sku = _uniqueNumberGenerator.Next().ToString()
				});
				//var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };
				var title = GetValueFromDescription<KioskMenuSections>(section.StrippedTitle);

				switch (title)
				{
					case KioskMenuSections.Whoppers:
					case KioskMenuSections.WhopperJrCheese:
					case KioskMenuSections.BeefBurgers:
					case KioskMenuSections.ChickenBurgers:
					case KioskMenuSections.SidesAndDips:
						ComboMealGeneration(tsMenu, section);
						break;
					case KioskMenuSections.FamilyMeals:
						FamilyMealGeneration(tsMenu, section);
						break;
					case KioskMenuSections.Favourites:
					case KioskMenuSections.Savers:
						FavouritesMealGeneration(tsMenu, section);
						break;
					case KioskMenuSections.KidsJuniorMeals:
						KidsMealGeneration(tsMenu, section);
						break;
					//case KioskMenuSections.Beverages:
					//	BeveragesGeneration(tsMenu, section, menuSection);
					//	break;
					//case KioskMenuSections.Desserts:
					//	DessertGeneration(tsMenu, section, menuSection);
					//	break;
					case KioskMenuSections.Offers:
						CouponMealGeneration(tsMenu, section);
						break;
					default: break;
				};
			}

			//SetDisplay Order
			//kioskMenu.sections.ForEach(x => x.orderindex = TSConstants.DisplayOrder.FirstOrDefault(y => y.Value == x.name).Key);
			//kioskMenu.sections = kioskMenu.sections.OrderBy(x => x.orderindex).ToList();

			//var jsonData = JsonConvert.SerializeObject(kioskMenu);
			//System.IO.File.WriteAllText(@"C:\Users\Stefan\Desktop\MenuGeneration\TS-Output.txtKiosk-Output.txt", jsonData);

			//return kioskMenu;
		}


		private void ComboMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{
			DefaultComboMeals(tsMenu, section);
			//KingBoxMealGeneration(tsMenu, section);
		}

		private void DefaultComboMeals(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{
			#region
			var groupedComboMeals = section.SectionItems
							.Where(item => item.Tags != null && item.Tags.Any(tag => !tag.Contains("KingBox")) && item.Tags.Count > 1 || item.Tags.Any(tag => tag == section.Title))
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
									  .ToLookup(cm => cm.Name, cm => cm.Meal)

							);


			if (section.Title.Contains("Sides & Dips"))
			{
				tsMenu.OutlierProducts.Reverse();
				var fries = tsMenu.OutlierProducts
				.GroupBy(product => TSConstants.DessertExclusions.Replace(product.Name, "").Trim())
				.Select(y => new
				{
					Key = y.Key,
					Items = y.Select(x => x).ToLookup(p => TSConstants.DessertExclusions.Replace(p.Name, ""), p => p)
				})
				.ToLookup(x => x.Key, x => x.Items);

				groupedComboMeals = groupedComboMeals.Concat(fries)
					.SelectMany(group => group, (outerGroup, innerGroup) => new { outerGroup.Key, InnerGroup = innerGroup })
					.ToLookup(x => x.Key, x => x.InnerGroup);
			}
			#endregion

			foreach (var item in groupedComboMeals.Where(x => x.Key is not null).Select(y => y))
			{
				var subMenuId = _uniqueNumberGenerator.Next().ToString();
				kioskMenu.menus.FirstOrDefault(menu => menu.name == section.StrippedTitle && !menu.sub_menus.Contains(subMenuId))
					?.sub_menus.Add(subMenuId);
				var subMenus = new SubMenus
				{
					id = subMenuId,
					name = item.Key,
					image_url = item.SelectMany(x => x).Select(y => y.LastOrDefault(z => !string.IsNullOrEmpty(z.ALaCarte.ImageUrl)))
					.FirstOrDefault()?.ALaCarte.ImageUrl
				};

				foreach (var meal in item.SelectMany(x => x))
				{
					var mealId = _uniqueNumberGenerator.Next().ToString();
					subMenus.items.Add(mealId);
					kioskMenu.items.Add(new Items
					{
						id = mealId,
						name = meal.Key.Replace("Meal", "").Trim(),
						image_url = meal.FirstOrDefault()?.ALaCarte.ImageUrl,
						options = GenerateComboMealOptions(meal)
					});
				}

				kioskMenu.sub_menus.Add(subMenus);
			}
				
		}

		private List<Options> GenerateComboMealOptions(IGrouping<string, Meal> meal)
		{
			var mealOptions = new List<Options>();
			
			foreach(var variant in meal)
			{
				mealOptions.Add(new Options
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					sku = GenerateSku(variant),
					price = GetVariantPrice(variant),
					name = GenerateVariantName(variant.Name, meal.Key),
					subtitle = GenerateVariantSubtitle(variant.Name),
					image_url = variant.ALaCarte.ImageUrl,
					ordering_price = variant.ALaCarte.Prices.FirstOrDefault()?.FormattedPrice,
					addons = variant.ALaCarte.CondimentGroups.Condiments.Select(condiment => new Addons
					{
						name = condiment.Name,
						minimum_select = condiment.MinimumCount,
						maximum_select = condiment.MaximumCount,
						items = condiment.CondimentRefItems.Select(item => new AddonItems
						{
							sku = $"{item.CondimentId}{Constants.MainItemCondimentsIdentifier}",
							name = item.Name,
							image_url = item.ImageUrl,
							price = item.Prices.FirstOrDefault()?.FormattedPrice,
							ordering_price = item.Prices.FirstOrDefault()?.FormattedPrice

						}).ToList()
					}).ToList(),
					sides = variant.Sides is not null ? variant.Sides.Select(side => new SideItems
					{
						id = _uniqueNumberGenerator.Next().ToString(),
						sku = $"{side?.MenuItemId}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}",
						name = side.Name, 
						image_url = side.ImageUrl,
						price = GetSideItemPrices(variant.Sides, side),
						ordering_price = side.Prices.FirstOrDefault()?.FormattedPrice
					}).ToList() : new List<SideItems>(),
					drinks = variant.Drinks is not null ? GetDrinkItems(variant) : new List<DrinkItems>()
				});
			}
			
			return mealOptions;
		}

		private void FamilyMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{
			var groupedFamilyComboMeals = tsMenu.ComboMeals
									.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.FamilyCombos.Any())
									.SelectMany(x => new[] { x.FamilyCombos },
												 (x, meal) => new { x.Name, Meal = meal })
									.ToLookup(
										x => x.Name,
										x => x.Meal
									);

			if (groupedFamilyComboMeals.Any())
			{
				foreach(var meal in groupedFamilyComboMeals.Where(fcm => fcm.Key is not null))
				{
					var mealId = _uniqueNumberGenerator.Next().ToString();
					kioskMenu.menus.FirstOrDefault(menu => menu.name == section?.StrippedTitle)?.items.Add(mealId);
					kioskMenu.items.Add(new Items
					{
						id = mealId,
						name = meal.Key,
						sku = meal.FirstOrDefault()?.FirstOrDefault()?.ComboMealId,
						image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						price = GetFamilyMealPricing(meal.SelectMany(cmi => cmi.SelectMany(y => y.ComboMealItems))),
						options = GenerateFamilyMealOptions(meal)
					});
				}

			}
		}

		private List<Options> GenerateFamilyMealOptions(IGrouping<string, List<ComboGroups>> meal, bool isKingBoxMeal = false)
		{
			var mealOptions = new List<Options>();
			bool mainItemCheckComplete = false;
			int mainItemCount = 0;
			foreach(var item in meal.SelectMany(item => item))
			{
				var isDrink = item.Name.Contains(TSConstants.Drinks);
				var comboMealItems = isDrink
				? item.ComboMealItems.Where(item => item.Tags is not null)
					.GroupBy(item => item.Tags.FirstOrDefault(tag => tag.StartsWith("02")))
					.Select(groupedDrinks => groupedDrinks.OrderBy(drink => drink?.Tags?.FirstOrDefault(tag => tag.StartsWith("03"))?.Split("-")[1]))
					.SelectMany(drinks => drinks).ToList() : item.ComboMealItems;
				//: isSide
				//? item.ComboMealItems.Where(item => !item.MenuItemName.Contains("Bacon"))
				mealOptions.Add(new Options
				{
					id = _uniqueNumberGenerator.Next().ToString(),
					label = GenerateLabel(item.Name),
					minimum_select = item.Count,
					maximum_select = item.Count,
					options = comboMealItems
					.Select(cmi => new Options
					{
						id = _uniqueNumberGenerator.Next().ToString(),
						sku = isDrink 
						? GenerateDrinkSku(cmi.Tags, cmi.MenuRefId)
						: isKingBoxMeal
						? cmi.MenuRefId
						: GenerateMainItemSku(cmi, item.IsMainGroup, ref mainItemCheckComplete, ref mainItemCount, comboMealItems.Count()),
						name = cmi?.MenuItemName,
						image_url = cmi?.ImageUrl,
						price = GetFamilyMealItemsPricing(cmi, comboMealItems),
						ordering_price = cmi?.ComboPrices.FirstOrDefault()?.FormattedPrice,
						addons = item.IsMainGroup || item.IsMainItem
						? cmi?.CondimentsGroups.Condiments.Select(condimentGroup => new Addons
						{
							name = condimentGroup.Name,
							minimum_select = condimentGroup.MinimumCount,
							maximum_select = condimentGroup.MaximumCount,
							items = condimentGroup.CondimentRefItems.Select(condiment => new AddonItems
							{
								sku = $"{condiment.CondimentId}{Constants.MainItemCondimentsIdentifier}",
								name = condiment.Name,
								image_url = condiment.ImageUrl,
								price = condiment.Prices.FirstOrDefault()?.FormattedPrice,
								ordering_price = condiment.Prices.FirstOrDefault()?.FormattedPrice
							}).ToList()
						}).ToList() : new List<Addons>(),
					}).ToList()
				.ToList()
				});
			}

			return mealOptions;
		}

		private void FavouritesMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{
			KingBoxMealGeneration(tsMenu, section);
			CouponMealGeneration(tsMenu, section);
		}

		private void KingBoxMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{

			var groupedKingBoxComboMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingBoxMeals.Any())
						.SelectMany(x => new[] { x.KingBoxMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);

			if (section?.StrippedTitle == "Savers")
			{
				groupedKingBoxComboMeals = tsMenu.ComboMeals
											.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.SaversMeals.Any())
											.SelectMany(x => new[] { x.SaversMeals },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);
			}

			if (groupedKingBoxComboMeals.Any())
			{
				foreach (var kingBoxMeal in groupedKingBoxComboMeals.Where(x => x.Key is not null))
				{

					var mealId = _uniqueNumberGenerator.Next().ToString();
					kioskMenu.menus.FirstOrDefault(menu => menu.name == section?.StrippedTitle)?.items.Add(mealId);
					kioskMenu.items.Add(new Items
					{
						id = mealId,
						name = kingBoxMeal.Key,
						sku = $"{kingBoxMeal.FirstOrDefault()?.FirstOrDefault()?.ComboMealId} - {kingBoxMeal.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.MenuRefId}",
						image_url = kingBoxMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						price = GetFamilyMealPricing(kingBoxMeal.SelectMany(cmi => cmi.SelectMany(y => y.ComboMealItems))),
						options = GenerateFamilyMealOptions(kingBoxMeal, true)
					});
				}

			}

		}

		private void CouponMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{
			var groupedCouponMeals = tsMenu.ComboMeals
											.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.CouponMeals.Any())
											.SelectMany(x => new[] { x.CouponMeals },
														 (x, meal) => new { x.Name, Meal = meal })
											.ToLookup(
												x => x.Name,
												x => x.Meal
											);

			if (groupedCouponMeals.Any())
			{
				foreach (var couponMeal in groupedCouponMeals.Where(x => x.Key is not null))
				{

					var mealId = _uniqueNumberGenerator.Next().ToString();
					kioskMenu.menus.FirstOrDefault(menu => menu.name == section?.StrippedTitle)?.items.Add(mealId);
					kioskMenu.items.Add(new Items
					{
						id = mealId,
						name = couponMeal.Key,
						sku = $"{couponMeal.FirstOrDefault()?.FirstOrDefault()?.ComboMealId} - {couponMeal.FirstOrDefault()?.FirstOrDefault().ComboMealItems.FirstOrDefault().MenuRefId}",
						image_url = couponMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						price = GetFamilyMealPricing(couponMeal.SelectMany(cmi => cmi.SelectMany(y => y.ComboMealItems))),
						options = GenerateFamilyMealOptions(couponMeal)
					});
				}
			}
		}

		private void KidsMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section)
		{
			var groupedKidsJuniorMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KidsJuniorMeals.Any())
						.SelectMany(x => new[] { x.KidsJuniorMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						//.OrderBy(group => sectionItemOrder.ContainsKey(group.Name) ? sectionItemOrder[group.Name] : int.MaxValue)
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);


			if (groupedKidsJuniorMeals.Any())
			{
				foreach (var kidsMeal in groupedKidsJuniorMeals.Where(x => x.Key is not null))
				{
					var mealId = _uniqueNumberGenerator.Next().ToString();
					kioskMenu.menus.FirstOrDefault(menu => menu.name == section?.StrippedTitle)?.items.Add(mealId);
					kioskMenu.items.Add(new Items
					{
						id = mealId,
						name = kidsMeal.Key,
						sku = $"{kidsMeal.FirstOrDefault()?.FirstOrDefault()?.ComboMealId} - {kidsMeal.FirstOrDefault()?.FirstOrDefault()?.ComboMealItems.FirstOrDefault()?.MenuRefId}",
						image_url = kidsMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						price = GetFamilyMealPricing(kidsMeal.SelectMany(cmi => cmi.SelectMany(y => y.ComboMealItems))),
						options = GenerateFamilyMealOptions(kidsMeal, true)
					});
				}
			}
		}

		private string GenerateMainItemSku(ComboMealItems cmi, bool isMainGroup, ref bool mainItemCheckComplete, ref int mainItemCount, int comboMealItemsCount)
		{
			mainItemCount++;

			if (mainItemCheckComplete)
			{
				return $"{cmi?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}";
			}

			if (mainItemCount == comboMealItemsCount)
			{
				mainItemCheckComplete = true;
			}

			if (isMainGroup)
			{
				return $"{cmi?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}{Constants.MainItemIdentifier}";
			}

			return $"{cmi?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}";
		}

		private string GenerateSku(Meal variant)
		{
			return variant.Name switch
			{
				TSConstants.LargeMeal => $"{variant.Id} - {variant.ALaCarte.MenuItemId} - L",
				TSConstants.MediumMeal => $"{variant.Id} - {variant.ALaCarte.MenuItemId} - M",
				_ => variant.ALaCarte.MenuItemId
			};
		}

		private string GenerateVariantName(string variantName, string mealName)
		{
			return variantName switch
			{
				TSConstants.LargeMeal => "Go Large",
				TSConstants.MediumMeal => "Medium",
				_ => mealName.Replace("Meal", "").Trim()
			};
		}

		private string GenerateVariantSubtitle(string variantName)
		{
			return variantName switch
			{
				TSConstants.LargeMeal => "Large Side & Drink",
				TSConstants.MediumMeal => "Medium Side & Drink",
				_ => string.Empty
			};
		}

		private decimal? GetVariantPrice(Meal meal)
		{
			return meal.Sides is null && meal.Drinks is null
											? meal.ALaCarte.Prices.FirstOrDefault()?.FormattedPrice
											: meal.ALaCarte.Prices.FirstOrDefault()?.FormattedPrice
											+ meal.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices.FirstOrDefault()?.FormattedPrice
											+ meal.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices.FirstOrDefault()?.FormattedPrice;
		}

		private decimal? GetFamilyMealPricing(IEnumerable<ComboMealItems> comboMealItems)
		{
			var defaultPrice = comboMealItems.Where(item => item.IsDefault).Sum(price => price.ComboPrices.FirstOrDefault()?.FormattedPrice);

			return defaultPrice;
		}

		private decimal? GetFamilyMealItemsPricing(ComboMealItems comboMealItem, IEnumerable<ComboMealItems> comboMealItems)
		{
			var test = comboMealItems.Where(item => item.IsDefault);
			var defaultPrice = comboMealItems.Where(item => item.IsDefault).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.FormattedPrice;

			return comboMealItem.ComboPrices.FirstOrDefault()?.FormattedPrice - defaultPrice;
		}

		private decimal? GetSideItemPrices(List<Sides> sides, Sides side)
		{
			var defaultPrice = sides.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.FormattedPrice;

			return side.Prices.FirstOrDefault()?.FormattedPrice -  defaultPrice;
		}

		private decimal? GetDrinkItemPrices(List<Drinks> drinks, Drinks drink)
		{
			var defaultPrice = drinks.Where(x => x.IsDefault).FirstOrDefault()?.Prices.FirstOrDefault()?.FormattedPrice;

			return drink.Prices.FirstOrDefault()?.FormattedPrice - defaultPrice < 0 
				? 0 
				:  drink.Prices.FirstOrDefault()?.FormattedPrice - defaultPrice;
		}

		private List<DrinkItems> GetDrinkItems(Meal variant)
		{
			var orderedDrinks = variant.Drinks.Where(item => item.DrinkTags is not null)
					.GroupBy(item => item.DrinkTags.FirstOrDefault(tag => tag.StartsWith("02")))
					.Select(groupedDrinks => groupedDrinks.OrderBy(drink => drink?.DrinkTags?.FirstOrDefault(tag => tag.StartsWith("03"))?.Split("-")[1]))
					.SelectMany(drinks => drinks).ToList();

			return orderedDrinks.Select(drink => new DrinkItems
			{
				id = _uniqueNumberGenerator.Next().ToString(),
				sku = GenerateDrinkSku(drink.DrinkTags, drink.MenuItemId),
				name = drink.Name,
				image_url = drink.ImageUrl,
				price = GetDrinkItemPrices(variant.Drinks, drink),
				ordering_price = drink.Prices.FirstOrDefault()?.FormattedPrice
			}).ToList();
		}

		private string GenerateDrinkSku(List<string> drinksTags, string sku)
		{
			if (drinksTags is not null)
			{
				var secondTag = drinksTags.OrderBy(x => x).Where(x => x.StartsWith("02")).FirstOrDefault();
				var strippedTag = secondTag is not null ? Regex.Replace(secondTag, @"[\d-]", "") : string.Empty;
				return strippedTag switch
				{
					Constants.HotBeverage or
						Constants.EspressoBeverage => $"{sku}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}--H",
					Constants.ColdBeverage => $"{sku}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}--C",
					Constants.ShakeBeverage => $"{sku}{Constants.OptionsUniqueIdentifier}{_uniqueNumberGenerator.Next()}--S",
					_ => string.Empty
				};
			}
			return string.Empty;
		}

		private string GenerateLabel(string name)
		{
			return name switch
			{
				var n when n.Contains(TSConstants.Small, StringComparison.OrdinalIgnoreCase) && !n.Contains(TSConstants.Drinks) 
				|| n.Contains(TSConstants.Sides) => "Choose Your Side",

				var n when n.Contains(TSConstants.Drinks, StringComparison.OrdinalIgnoreCase)
				|| n.Contains(TSConstants.KingDrink) => "Choose Your Drink",

				var n when n.Contains(TSConstants.Nuggets, StringComparison.OrdinalIgnoreCase) => "Choose Your Nuggets",

				var n when n.Contains(TSConstants.Wings, StringComparison.OrdinalIgnoreCase) => "Choose Your Wings",

				var n when n.Contains(TSConstants.Toy, StringComparison.OrdinalIgnoreCase) => "Choose Your Toy",
				_ => "Choose Your Burger"
			};
		}
	}
}
