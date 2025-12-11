using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Common;
using CSharpFunctionalExtensions;
using Humanizer;
using Kiosk.Menu;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualBasic;
using Newtonsoft.Json;
using PoS;
using PoS.TransactionServices;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;
using TransactionServices;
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
		private readonly TSSignInService _signInService;
		private readonly ILogger _logger;
		private readonly UniqueId _uniqueNumberGenerator = new();
		private bool _classic;


		private KioskMenu kioskMenu = new KioskMenu();

		public TransactionServicesKioskMenuGenerator(ILogger<TransactionServicesKioskMenuGenerator> logger, TransactionService transactionService, 
			IOptions<MenuGenerationSettings> menuGenerationSettings, ITokenService tokenService, IBlobClientService blobClientService, TSSignInService signInService,
			ITSAuthenticationService tsAuthenticationService) : base(logger, transactionService)
		{
			_menuGenerationSettings = menuGenerationSettings.Value;
			_service = transactionService;
			_logger = logger;
			_tokenService = tokenService;
			_blobService = blobClientService;
			_signInService = signInService;
			_tsAuthenticationService = tsAuthenticationService;
		}


		public async Task<Result<string>> MenuGenerator(string storeId)
		{
			var tsMenu = await GetTransactionServicesMenu(storeId, TSConstants.KioskRevenueCentre); // Map StoreId in config to Store Idin MenuSumarry call

			if(tsMenu.IsFailure)
			{
				_logger.LogError($"Failed to retrieve menu:{tsMenu.Error}");
				return $"Failed to retrieve menu:{tsMenu.Error}";
			}

			_classic = tsMenu.Value.ComboMeals.Any(comboMeal => comboMeal.Name.Contains(TSConstants.Bacon, StringComparison.OrdinalIgnoreCase));

			var menuType = _classic ? TSConstants.Classic : TSConstants.Halaal;

			var kioskMenu = JsonConvert.SerializeObject(PopulateKioskMenu(tsMenu.Value, menuType));
			//System.IO.File.WriteAllText(@"C:\Users\MickyleO\Desktop\Kiosk\TS-OutputNew.json", kioskMenu);
			return kioskMenu;
		}



		private KioskMenu PopulateKioskMenu(TSMenu tsMenu, string menuType)
		{

			kioskMenu.name = $"{MenuName} - {menuType}";
			kioskMenu.menu_type = menuType;

			foreach (var section in tsMenu.OrderedSections.Where(x => !TSConstants.KioskExcludedSections.Any(y => x.Title.Contains(y))))
			{
				var menuSection = new Section() { name = section.StrippedTitle, sku = _uniqueNumberGenerator.Next().ToString() };

				switch (section.StrippedTitle.DehumanizeTo<KioskMenuSections>())
				{
					case KioskMenuSections.Whoppers:
					case KioskMenuSections.BeefBurgers:
					case KioskMenuSections.ChickenBurgers:
					case KioskMenuSections.SidesAndDips:
					case KioskMenuSections.NewOnTheMenu:
					case KioskMenuSections.Breakfast:
						ComboMealGeneration(tsMenu, section, menuSection);
						break;
					case KioskMenuSections.FamilyMeals:
						FamilyMealGeneration(tsMenu, section, menuSection);
						break;
					case KioskMenuSections.Favourites:
					case KioskMenuSections.KingValueMeals:
						FavouritesMealGeneration(tsMenu, section, menuSection);
						break;
					case KioskMenuSections.KidsJuniorMeals:
						KidsMealGeneration(tsMenu, section, menuSection);
						break;
					case KioskMenuSections.Beverages:
						BeveragesGeneration(tsMenu, section, menuSection);
						break;
					case KioskMenuSections.Desserts:
						DessertGeneration(tsMenu, section, menuSection);
						break;
					case KioskMenuSections.Coupons:
						CouponMealGeneration(tsMenu, section, menuSection);
						break;
					default: break;
				};
			}

			foreach (var option in kioskMenu.options)
			{
				if (!option.items.Any())
				{
					Console.WriteLine($"Option: {option} item is empty");
				}
			}
		
			//SetDisplay Order
			kioskMenu.sections.ForEach(x => x.orderindex = tsMenu.SectionOrderIndex.FirstOrDefault(section => section.Value.Contains(x.name)).Key);
			kioskMenu.sections = kioskMenu.sections.OrderBy(x => x.orderindex).ToList();
			kioskMenu.condiments_checklist = new List<string>
			{
				"Coupons",
				"Family Meals",
				"Favourites"
			};

			return kioskMenu;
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
				groupedComboMeals = section.SectionItems.Where(item => item.NotTwoForDeal)
					.Join(tsMenu.ComboMeals.Where(cm => cm.SectionTitle.Contains(section.StrippedTitle)),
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

			if(section.StrippedTitle == KioskMenuSections.SidesAndDips.Humanize() || section.StrippedTitle == KioskMenuSections.Breakfast.Humanize())
			{
				if(section.StrippedTitle == KioskMenuSections.Breakfast.Humanize())
				{
                    groupedComboMeals = tsMenu.ComboMeals.Where(meal => meal.SectionTitle.Contains("Breakfast"))
						.OrderBy(product => product?.Tags.FirstOrDefault(tag => tag.StartsWith("03"))?.Split("-")[1])
						.GroupBy(p =>
						{
							var breakfastTags = p?.Tags.FirstOrDefault(t => t.StartsWith("02-"));
							return breakfastTags;
						})
                        .OrderBy(g =>
                        {
							if (g.Key is not null)
							{
								var key = g.Key;
								return key.Contains('-') && key.Split('-').Length > 1 ? key.Split('-')[1] : key;
							}
							return string.Empty;
                        })
                        .ToLookup(x =>
                            x.Key,
                            x => x
                                      .SelectMany(meal => new[] { meal.LargeMeal, meal.MediumMeal, meal.ALaCarte },
                                          (x, z) => new { x.Name, Meal = z })
                                      .Where(x => x.Meal is not null)
                                      .ToLookup(cm => cm.Name, cm => cm.Meal));

				}
				else
				{
					tsMenu.OutlierProducts.Reverse();
					var fries = tsMenu.OutlierProducts.Where(product => product.ALaCarte.Tags.Any(tag => tag.Contains(KioskMenuSections.SidesAndDips.Humanize())))
					.GroupBy(product =>
					{
						var cleanedName = TSConstants.DessertExclusions.Replace(product.Name, "").Trim();
						return product.Name.Contains("Dip") || product.Name.Contains("Sachet")
							? TSConstants.DipsAndSauces
							: cleanedName;
					})
						.ToList()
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
			}
			

			var addOnSection = CreateAddOnSection(section.Title);

			foreach (var item in groupedComboMeals.Where(x => !string.IsNullOrEmpty(x.Key)).Select(y => y))
			{
				var mapSkuToVariantId = new Dictionary<string, int>();
				var meals = item?.FirstOrDefault()?.Select(x => x);
				var variantCount = item?.SelectMany(x => x).Count();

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
									: x.Name.Contains(TSConstants.Only) || x.ALaCarte.IsBreakfast
									? $"{meal.Key.Replace("Meal", "").Trim()}"
									: x.Name.Contains(TSConstants.Medium)
									? TSConstants.Medium
									: TSConstants.LargeMealTitle;
								var subtitle = x.Name.Contains(TSConstants.Only) || x.ALaCarte.IsBreakfast
									? string.Empty
									: x.Name.Contains(TSConstants.Medium)
									? TSConstants.MediumMealSubtitle
									: TSConstants.LargeMealSubtitle;

								var printName = x.Name.Contains(TSConstants.Only) || x.ALaCarte.IsBreakfast
									? $"{x.ALaCarte.Name}"
									: $"{x.ALaCarte.Name} ({name.Replace("Meal", "").Trim()})";

								return new Kiosk.Menu.Variant
								{
									name = printName.Contains("Sachet") || printName.Contains("Dip") ? string.Empty : name,
									subtitle = printName.Contains("Sachet") || printName.Contains("Dip") ? string.Empty : subtitle,
									id = variantId,
									print_name = printName.Contains("Sachet") || printName.Contains("Dip") ? x.Name : printName,
									sku = sku,
									image_url = x.ALaCarte.ImageUrl,
									options = CreateComboAddOnVariantOption(x, m => kioskMenu.options.Add(m)),
									visible = true,
									price = GetVariantPrice(x),
									ordering_price = x.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice,
								};
							}).ToList()
						});
					}
				}
				var orderTag = section?.SectionItems?
										.FirstOrDefault(sectionItem => sectionItem.ItemName == item.Key)?
										.Tags?
										.FirstOrDefault(tag => tag.StartsWith("03"))?
										.Split('-')[1] ?? "0";
				var name = section?.StrippedTitle == MenuSections.Breakfast.Humanize()
							? (item?.Key?.Contains("-") == true ? item?.Key?.Split("-")[2] : item?.Key)
							: (item?.Key?.Contains("Meal") == true ? item?.Key?.Replace("Meal", "").Trim() 
							: item?.Key);

				menuSection.items.Add(new Item
				{
					name = name,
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
						var orderTag = section?.SectionItems?
										.FirstOrDefault(item => item.ItemName == y.Key)?
										.Tags?
										.FirstOrDefault(tag => tag.StartsWith("03"))?
										.Split('-')[1] ?? "0";
						return new Kiosk.Menu.Variant
						{
							name = y.Key.Replace("Meal", "").Trim(),
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = y.Where(x => x.ALaCarte is not null).LastOrDefault().ALaCarte.ImageUrl,
							_default = true,
							visible = true,
							addons = CreateComboMealAddOn(y.ToList(), (m) => kioskMenu.addons.Add(m), mapSkuToVariantId),
							orderindex = int.Parse(orderTag ?? "0")
						};
					})).ToList() : new List<Kiosk.Menu.Variant>(),
					mealOptions = variantCount < 2 ? GenerateMealOptions(item, item.Key, section.StrippedTitle) : new List<MealOptions>(),
					orderindex = int.Parse(orderTag ?? "0"),
				});
			}

			if (addOnSection.items.Any())
			{
				kioskMenu.variants.Add(addOnSection);
				kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}

			if (section?.StrippedTitle != KioskMenuSections.Favourites.Humanize())
			{
				menuSection.items.ForEach(item =>
				item.variants = item.variants.OrderBy(variant => variant.orderindex).ToList());
				AddMenuSection(menuSection);
			}

			if (section?.StrippedTitle == KioskMenuSections.Favourites.Humanize())
			{
				var tshirts = tsMenu.OutlierProducts
					.Where(p =>
						p?.ALaCarte?.Tags != null
						&& p.ALaCarte.Tags.Any(t => t == "01-03-Favourites")
						&& (p.ALaCarte.Name.Contains("T-Shirt", StringComparison.OrdinalIgnoreCase)
							|| p.ALaCarte.Name.Contains("Tshirt", StringComparison.OrdinalIgnoreCase)))
					.ToList();

				foreach (var product in tshirts)
				{
					var variantId = _uniqueNumberGenerator.Next();
					var price = product.ALaCarte.Prices?.FirstOrDefault()?.FormattedPrice ?? 0m;

					var orderTag = product.ALaCarte.Tags?
						.FirstOrDefault(tag => tag.StartsWith("03-"))?
						.Split('-')
						.ElementAtOrDefault(1);

					var orderIndex = int.TryParse(orderTag, out var idx) ? idx : 0;

					var optionRefs = new List<OptionReference>();
					if (product.ALaCarte.CondimentGroups?.Condiments != null
						&& product.ALaCarte.CondimentGroups.Condiments.Any())
					{
						var mainItemOptions = MainItemOptions(
							product.ALaCarte.CondimentGroups,
							null,
							null,
							product.ALaCarte.Name);

						mainItemOptions.ForEach(opt => kioskMenu.options.Add(opt));
						optionRefs.AddRange(mainItemOptions.Select(opt => new OptionReference(opt)));
					}

					menuSection.items.Add(new Item
					{
						name = product.ALaCarte.Name,
						id = _uniqueNumberGenerator.Next(),
						sku = product.ALaCarte.MenuItemId,
						visible = true,
						image_url = product.ALaCarte.ImageUrl,
						orderindex = orderIndex,
						has_sub_menu = false,
						variants = new List<Kiosk.Menu.Variant>
						{
							new Kiosk.Menu.Variant
							{
								name = product.ALaCarte.Name,
								id = variantId,
								sku = product.ALaCarte.MenuItemId,
								visible = true,
								image_url = product.ALaCarte.ImageUrl,
								price = price,
								ordering_price = price,
								options = optionRefs,
								addons = new List<AddOnReference>(),
								has_identical_display = false,
								_default = false,
								orderindex = 0
							}
						}
					});
				}
			}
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

				if (item.ALaCarte.IsDiscountAddon)
					kioskMenu.breakfast_discount_addons.Add(new BreakfastDiscountAddons
					{
						name = item.Name,
						sku = $"{item.ALaCarte.MenuItemId}--D",
						discount_price = decimal.Parse(item.ALaCarte?.Tags.FirstOrDefault(tag => tag.Contains("Discount")).Split("-")[1].Trim()),
						image_url = item.ALaCarte.ImageUrl
					});

				var isKingValueAlacarte = sectionTitle == KioskMenuSections.KingValueMeals.Humanize();
				var isBreakfastAlacarte = sectionTitle == KioskMenuSections.Breakfast.Humanize();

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
									: isKingValueAlacarte || isBreakfastAlacarte
									? alacarteItemName.Replace("Meal", "").Trim()
									: TSConstants.LargeMealTitle;

				var subtitle = item.Name.Contains(TSConstants.Medium) && !item.Name.Contains(TSConstants.Fries)
					? TSConstants.MediumMealSubtitle
					: item.Name.Contains(TSConstants.Fries) || item.Name.Contains(TSConstants.Only) || isKingValueAlacarte || isBreakfastAlacarte
					? string.Empty
					: TSConstants.LargeMealSubtitle;

				var printName = item.Name.Contains(TSConstants.Only) || item.Name.Contains(TSConstants.Fries)
									? $"{item.ALaCarte.Name}"
									: isKingValueAlacarte || isBreakfastAlacarte
									? alacarteItemName.Replace("Meal", "").Trim()
									: $"{item.ALaCarte.Name}({name.Replace("Meal", "").Trim()})";


				var mealOption = new MealOptions
				{
					id = _uniqueNumberGenerator.Next(),
					name = name,
					subtitle = subtitle,
					print_name = printName,
					image_url = item.ALaCarte.ImageUrl,
					sku = sku,
					options = CreateComboAddOnVariantOption(item, m => kioskMenu.options.Add(m)),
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
				ordering_price = options.FirstOrDefault().IsMegaKingBox
				? 0
				: options.Where(x => x.IsMainItem || x.IsMainGroup).FirstOrDefault().ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().FormattedPrice,
				sku = $"{options.FirstOrDefault().ComboMealId} - {options.FirstOrDefault().ComboMealItems.FirstOrDefault().MenuRefId} - #{GenerateUniqueNumber(items.Key)}#",
				options = CreateKidsMealOption(options.ToList(), (m) => kioskMenu.options.Add(m)),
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
			DefaultFamilyMeals(tsMenu, section, menuSection);
			KingBoxMealGeneration(tsMenu, section, menuSection);
		}

		private void DefaultFamilyMeals(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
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
				var addOnSection = CreateAddOnSection(section.Title);
				//Family Meals Logic
				foreach (var familyMeal in groupedFamilyComboMeals.Where(x => x.Key is not null))
				{
					var familyMealFlattened = familyMeal.SelectMany(x => x).ToList();
					var options = familyMealFlattened.Where(x => x.Name.Contains("Fries") || x.Name.Contains("Drink")).ToList();
					var addOns = familyMealFlattened.Except(options).ToList();

					foreach (var meal in addOns)
					{
						var comboMealItems = !_classic
							? meal.ComboMealItems.Where(item => !item.MenuItemName.Contains(TSConstants.Bacon))
							: meal.ComboMealItems;

						addOnSection.items.Add(new Item
						{
							name = meal.Name,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							visible = true,
							image_url = meal.ImageUrl,
							variants = comboMealItems.Select(x =>
							{
								return new Kiosk.Menu.Variant
								{
									name = x.MenuItemName,
									id = _uniqueNumberGenerator.Next(),
									price = (int)Math.Truncate(MainAddOnItemPricing(x)),
									ordering_price = x?.ComboPrices?.FirstOrDefault()?.FormattedPrice,
									sku = x?.MenuRefId.ToString(),
									options = CreateAddOnVarientOption(x, (m) => kioskMenu.options.Add(m)),
									visible = true
								};
							}).ToList()
						});
					}

					menuSection.items.Add(new Item
					{
						name = familyMeal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = familyMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						description = familyMeal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						variants = familyMeal.Select(x =>
						{
							var mapSkuToVariantId = PopulateSkuToVariantId(kioskMenu);
							return new Kiosk.Menu.Variant
							{
								name = familyMeal.Key,
								id = _uniqueNumberGenerator.Next(),
								price = MainFamilyMealItemPricing(x),
								sku = x.FirstOrDefault().ComboMealId,
								image_url = familyMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
								options = CreateFamilyMealOption(familyMealFlattened, (m) => kioskMenu.options.Add(m)),
								visible = true,
							};
						}).ToList()
					});
				}

				if (addOnSection.items.Any())
				{
					kioskMenu.variants.Add(addOnSection);
					kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

				AddMenuSection(menuSection);
			}
		}

		private void FavouritesMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			KingBoxMealGeneration(tsMenu, section, menuSection);
			CouponMealGeneration(tsMenu, section, menuSection);

			if(section?.StrippedTitle == KioskMenuSections.KingValueMeals.Humanize() || section?.StrippedTitle == KioskMenuSections.Favourites.Humanize())
				DefaultComboMeals(tsMenu, section, menuSection);

			if (section?.StrippedTitle == KioskMenuSections.Favourites.Humanize())
				KidsMealGeneration(tsMenu, section, menuSection);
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

			if (groupedKingBoxComboMeals.Any() && section?.StrippedTitle != MenuSections.Favourites.Humanize())
			{
				foreach (var meal in groupedKingBoxComboMeals.Where(x => x.Key is not null))
				{
					var orderTag = section?.SectionItems?
										.FirstOrDefault(item => item.ItemName == meal.Key)?
										.Tags?
										.FirstOrDefault(tag => tag.StartsWith("03"))?
										.Split('-')[1] ?? "0";

					menuSection.items.Add(new Item
					{
						name = meal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						description = meal.FirstOrDefault()?.FirstOrDefault()?.Description,
						visible = true,
						image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						variants = meal.Select(x => new Kiosk.Menu.Variant
						{
							name = meal.Key,
							id = _uniqueNumberGenerator.Next(),
							price = AlternativeMainItemPricing(x),
							ordering_price = x.FirstOrDefault().ComboMealItems.FirstOrDefault().ComboPrices.FirstOrDefault().FormattedPrice,
							sku = $"{x.FirstOrDefault().ComboMealId} - {x.FirstOrDefault().ComboMealItems.FirstOrDefault().MenuRefId} - #{GenerateUniqueNumber(meal.Key)}#",
							image_url = meal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
							options = CreateKingBoxMealOption(x, (m) => kioskMenu.options.Add(m))
						}).ToList(),
						orderindex = int.Parse(orderTag ?? "0")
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
			var sectionItemOrder = section.SectionItems.OrderBy(si =>
			{
				var last = si.Tags.FirstOrDefault(tag => tag.StartsWith("03-")) ?? string.Empty;
				if (string.IsNullOrEmpty(last))
				{
					return string.Empty;
				}
				return last.Contains("-") && last.Split('-').Length > 1 ? last.Split('-')[1] : last;
			}).Select((si, index) => new { si.ItemName, Index = index })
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

			if(section?.StrippedTitle == MenuSections.Favourites.Humanize())
			{
				groupedKidsJuniorMeals = tsMenu.ComboMeals
						.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.KingBoxMeals.Any())
						.SelectMany(x => new[] { x.KingBoxMeals },
									 (x, meal) => new { x.Name, Meal = meal })
						.OrderBy(group => sectionItemOrder.ContainsKey(group.Name) ? sectionItemOrder[group.Name] : int.MaxValue)
						.ToLookup(
							x => x.Name,
							x => x.Meal
						);
			}


			if (groupedKidsJuniorMeals.Any())
			{
				foreach (var meal in groupedKidsJuniorMeals.Where(x => x.Key is not null))
				{
					var orderTag = section?.SectionItems?
										.FirstOrDefault(item => item.ItemName == meal.Key)?
										.Tags?
										.FirstOrDefault(tag => tag.StartsWith("03"))?
										.Split('-')[1] ?? "0";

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
						mealOptions = GenerateKidsMealOptions(meal),
						orderindex = int.Parse(orderTag ?? "0")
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

								return new Kiosk.Menu.Variant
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
								return new Kiosk.Menu.Variant
								{
									name = $"{y.Key}",
									id = _uniqueNumberGenerator.Next(),
									price = default,
									sku = _uniqueNumberGenerator.Next().ToString(),
									_default = false,
									has_identical_display = true,
									image_url = y.FirstOrDefault().ImageUrl,
									addons = CreateBeveragesAddOn(y.ToList(), (m) => kioskMenu.addons.Add(m),mapSkuToVariantId)
								};
							}).ToList()
						});
					}
				}

				if (addOnSection.items.Any())
				{
					kioskMenu.variants.Add(addOnSection);
					kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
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
								var variantList = new List<Kiosk.Menu.Variant>();
								foreach (var variant in variants)
								{
									var variantId = _uniqueNumberGenerator.Next();

									if (!mapSkuToVariantId.ContainsKey(variant.MenuItemId))
									{
										mapSkuToVariantId.Add(variant.MenuItemId, variantId);
									}

									var shakeVariant = new Kiosk.Menu.Variant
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
						.Select(x => new Kiosk.Menu.Variant
						{
							name = x.Name,
							id = _uniqueNumberGenerator.Next(),
							price = x.Prices.Any() ? x.Prices.FirstOrDefault()?.FormattedPrice : 0,
							ordering_price = x.Prices.FirstOrDefault()?.FormattedPrice,
							sku = x.MenuItemId,
							image_url = x.ImageUrl,
							options = x.CondimentsGroups.Condiments.Any()
							? CreateDessertOptions(x, (m) => kioskMenu.options.Add(m)) 
							: new List<OptionReference>(),
						}).ToList()
						: dessert.Desserts.GroupBy(y => TSConstants.KioskBeverageExclusions.Replace(y.Name, "").Trim())
						.Select(x => new Kiosk.Menu.Variant
						{
							name = x.Key,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							image_url = x.FirstOrDefault()?.ImageUrl,
							addons = CreateDessertShakeAddOn(x.ToList(), (m) => kioskMenu.addons.Add(m), mapSkuToVariantId)
						}).ToList()
					});
				}

				if (addonSection.items.Any())
				{
					kioskMenu.variants.Add(addonSection);
					kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

				AddMenuSection(menuSection);
			}
		}



		private void CouponMealGeneration(TSMenu tsMenu, PoS.TransactionServices.DTO.Section? section, Section menuSection)
		{
			var groupedCouponMeals = tsMenu.ComboMeals
										.Where(x => section.SectionItems.Any(y => y.ItemName == x.Name) && x.CouponMeals.Any())
										.OrderBy(x =>
										{
											var item = section.SectionItems.FirstOrDefault(y => y.ItemName == x.Name);
											return item?.Tags?.LastOrDefault() ?? string.Empty;
										})
										.SelectMany(x => new[] { x.CouponMeals },
										 (x, meal) => new { x.Name, Meal = meal })
										.ToLookup(x => x.Name, x => x.Meal);


			if (groupedCouponMeals.Any())
			{
				var addOnSection = CreateAddOnSection(section.Title);
				foreach (var couponMeal in groupedCouponMeals.Where(x => x.Key is not null))
				{
					var orderTag = section?.SectionItems?
										.FirstOrDefault(item => item.ItemName == couponMeal.Key)?
										.Tags?
										.FirstOrDefault(tag => tag.StartsWith("03"))?
										.Split('-')[1] ?? "0";

					var flattenedCouponMeal = couponMeal.SelectMany(meal => meal).ToList();

					var options = flattenedCouponMeal.Where(x => x.Name.Contains("Drink") || x.Name.Contains("Shake")
					|| x.Name.Contains("Med Salted Caramel")).ToList();
					var addOns = flattenedCouponMeal.Except(options).ToList();

					foreach (var meal in addOns)
					{
						addOnSection.items.Add(new Item
						{
							name = meal.Name,
							id = _uniqueNumberGenerator.Next(),
							sku = _uniqueNumberGenerator.Next().ToString(),
							visible = true,
							image_url = meal.ImageUrl,
							variants = meal.ComboMealItems.Select(x =>
							{
								return new Kiosk.Menu.Variant
								{
									name = x.MenuItemName,
									id = _uniqueNumberGenerator.Next(),
									price = (int)Math.Truncate(MainAddOnItemPricing(x)),
									sku = x?.MenuRefId.ToString(),
									options = CreateAddOnVarientOption(x, (m) => kioskMenu.options.Add(m)),
									visible = true

								};
							}).ToList(),
						});
					}


					menuSection.items.Add(new Item
					{
						name = couponMeal.Key,
						id = _uniqueNumberGenerator.Next(),
						sku = _uniqueNumberGenerator.Next().ToString(),
						image_url = couponMeal.FirstOrDefault()?.FirstOrDefault()?.ImageUrl,
						visible = true,
						description = couponMeal.FirstOrDefault()?.FirstOrDefault()?.Description,
						variants = couponMeal.Select(x =>
						{
							var mealPrice = CouponMainItemPricing(x, couponMeal.Key);
							var mapSkuToVariantId = PopulateSkuToVariantId(kioskMenu);
							return new Kiosk.Menu.Variant
							{
								name = couponMeal.Key,
								id = _uniqueNumberGenerator.Next(),
								price = mealPrice,
								sku = x.Select(y => y.ComboMealId).FirstOrDefault(),
								_default = true,
								visible = true,
								image_url = couponMeal.FirstOrDefault()?.FirstOrDefault().ImageUrl,
								options = CreateCouponMealOption(flattenedCouponMeal, mealPrice, (m) => kioskMenu.options.Add(m))
							};
						}).ToList(),
						orderindex = int.Parse(orderTag ?? "0")
					});
				}
				if (addOnSection.items.Any())
				{
					kioskMenu.variants.Add(addOnSection);
					kioskMenu.variants.ForEach(x => x.id = _uniqueNumberGenerator.Next());
				}

				if (section.StrippedTitle != KioskMenuSections.Favourites.Humanize() && section.StrippedTitle != KioskMenuSections.KingValueMeals.Humanize())
				{
					AddMenuSection(menuSection);
				}
			}
		}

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

		private decimal CouponMainItemPricing(List<ComboGroups> comboGroup, string mealName)
		{
			if(mealName.Contains("Bundle", StringComparison.OrdinalIgnoreCase))
			{
				decimal totalPrice = 0;
				comboGroup.ForEach(group =>
				{
					if (group.ComboMealItems.Count() > 1)
					{
						if (group.ComboMealItems.FirstOrDefault()?.IsShake == true)
						{
							totalPrice += group.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.FormattedPrice ?? 0m;
						}
						else
						{
							totalPrice += (decimal?)group.ComboMealItems.FirstOrDefault(item => item.IsDefault)?.ComboPrices?.FirstOrDefault()?.FormattedPrice ?? 0m;
						}
					}
					else
						totalPrice += group.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.FormattedPrice ?? 0m;
				});

				return totalPrice;
			}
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

		private static List<decimal> GetDefaultSidesDrinksPrices(List<ComboGroups> comboGroups, IEnumerable<ComboGroups> defaultMainItems)
		{
			var unconventionalPrices = comboGroups
				.Where(g => g.UnconventionalCouponGroup)
				.SelectMany(g => g.ComboMealItems.SelectMany(i => i.ComboPrices.Select(p => p.FormattedPrice)))
				.ToList();

			var isKingSizeCoupon = comboGroups.Any(g => g.ComboMealItems.Any(i => i.IsDefault)) &&
								   defaultMainItems.Any(g => g.Name.Contains(TSConstants.KingDrink));

			var filteredGroups = comboGroups.Except(defaultMainItems).ToList();

			List<decimal> GetPrices(Func<ComboMealItems, bool> predicate) =>
				filteredGroups
					.SelectMany(g => g.ComboMealItems.Where(predicate))
					.SelectMany(i => i.ComboPrices.Select(p => p.FormattedPrice))
					.ToList();

			return isKingSizeCoupon
				? GetPrices(i => i.IsDefault)
				: comboGroups.Any(g => g.Name.Contains(TSConstants.Large))
					? GetPrices(i => i.Tags is not null && i.IsLargeDefault).Concat(unconventionalPrices).ToList()
					: GetPrices(i => i.Tags is not null && i.IsMediumDefault).Concat(unconventionalPrices).ToList();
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
				? "Choose Your Item"
				: isDrink
				? "Choose Your Drink"
				: "Choose Your Side"
			};
			
			var defaultPrice = FindLowestDefaultPrice(comboGroups.ComboMealItems);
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
					: comboMealItem.CondimentsGroups.Condiments.Any(x => x.CondimentGroupRefId == 149 || x.CondimentGroupRefId == 203)
					? comboMealItem.CondimentsGroups.Condiments.OrderBy(x => x.CondimentGroupRefId)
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
								ordering_price = item?.ALaCarte.Prices?.FirstOrDefault()?.FormattedPrice ?? 0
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
					if (item.IsDiscountAddon)
						kioskMenu.breakfast_discount_addons.Add(new BreakfastDiscountAddons
						{
							name = item.Name,
							sku = $"{item.MenuItemId}--D",
							discount_price = decimal.Parse(item?.DrinkTags.FirstOrDefault(tag => tag.Contains("Discount")).Split("-")[1].Trim()),
							image_url = item.ImageUrl
						});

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
			var comboPrice = item.Sides is not null && item.Drinks is not null
				? (item.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice ?? 0)
											+ (item.Sides?.FirstOrDefault(x => x.IsDefault)?.Prices.FirstOrDefault()?.FormattedPrice ?? 0)
											+ (item.Drinks?.FirstOrDefault(x => x.IsDefault)?.Prices.FirstOrDefault()?.FormattedPrice ?? 0)
											: item.ALaCarte?.Prices?.FirstOrDefault()?.FormattedPrice ?? 0;
			return comboPrice;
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
				var mainItemOptions = (!item.IsMainItem && !item.IsMainGroup) || item.IsMegaKingBox ? SideItemKidsMealOptions(item.ComboMealItems, item.Name, item.IsMegaKingBox) : MainItemKidsMealOptions(item.ComboMealItems.FirstOrDefault().CondimentsGroups);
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
				: condimentGroups.Condiments.Any(x => x.CondimentGroupRefId == 203 || x.CondimentGroupRefId == 201 || x.CondimentGroupRefId == 149 || x.Name.Contains("Breakfast", StringComparison.OrdinalIgnoreCase))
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
				var orderedDrinks = drinkGroups.SelectMany(group => group.OrderBy(drink =>
				{
					var tag = drink.DrinkTags.FirstOrDefault(t => t.StartsWith("03") && !string.IsNullOrEmpty(t));
					return tag != null && tag.Split('-').Length > 1 ? tag.Split('-')[1] : string.Empty;
				})).ToList();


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
						? (drink.IsDefault || (drink.Prices?.FirstOrDefault()?.FormattedPrice - defaultPrice) < 0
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
			var isSide = mealName.ToLower().Contains("fries") || mealName.ToLower().Contains(TSConstants.Sides, StringComparison.OrdinalIgnoreCase);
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

		private List<Kiosk.Menu.Option> SideItemKidsMealOptions(IEnumerable<ComboMealItems> comboMealItems, string mealName, bool isMegaKingBox)
		{
			List<Option> options = new List<Option>();
			var isDrink = mealName.ToLower().Contains(TSConstants.Drinks.ToLower());
			var isSide = mealName.ToLower().Contains(TSConstants.Sides.ToLower());
			var optionId = _uniqueNumberGenerator.Next();

			Kiosk.Menu.Option category = new Kiosk.Menu.Option()
			{
				id = _uniqueNumberGenerator.Next(),
				name = mealName,
				maximum_select = 1,
				minimum_select = 1,
				sku = $"{_uniqueNumberGenerator.Next()}",
				label = isDrink ?
				"Choose Your Drink"
				: isSide
				? "Choose Your Side"
				: $"Choose Your {mealName}",
			};

			var defaultPrice = comboMealItems.Any(x => x.Tags is not null && x.Tags.Any(x => x.Contains("Default"))) ? comboMealItems.Where(x => x.Tags.Any(x => x.Contains("Default"))).FirstOrDefault()?.ComboPrices.FirstOrDefault()?.FormattedPrice : (decimal)0.00;

			foreach (var item in comboMealItems)
			{
				category.items.Add(new Item()
				{
					id = _uniqueNumberGenerator.Next(),
					name = item?.MenuItemName,
					sku = isDrink 
							? $"{item?.MenuRefId.ToString()}{Constants.BeverageCategorySeperator}{BeverageTypeIdentifier(item.Tags)}"
							: isMegaKingBox && item.IsMainMegaKingBoxItem
							? $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}{Constants.MainItemIdentifier}"
							: $"{item?.MenuRefId.ToString()}{Constants.OptionsUniqueIdentifier}{optionId}",
					_default = item.Tags is not null ? item.Tags.Any(x => x.Contains("Default")) : false,
					price = isMegaKingBox
								? 0
								: item.Tags is null 
								|| !item.Tags.Any(x => x.Contains("Default"))
								|| item.MenuItemName.Contains(TSConstants.Large) 
								? item?.ComboPrices?.FirstOrDefault()?.FormattedPrice - defaultPrice 
								: 0,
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

		private List<AddOnReference> CreateFamilyMealAddOn(List<ComboGroups> comboGroups, Action<Addon> addOptionToMenu, Dictionary<string, int> mapSkuToVariantId = default!)
		{
			var addOnList = new List<AddOnReference>();
			foreach (var item in comboGroups)
			{
				var mainItemAddOns = comboGroups != null ? MainItemFamilyMealAddOns(item.ComboMealItems, item.Name, mapSkuToVariantId) : new List<Addon>();
				mainItemAddOns.ForEach(option => addOptionToMenu(option));
				addOnList.AddRange(mainItemAddOns.Select(x => new Kiosk.Menu.AddOnReference(x)));
			}
			return addOnList;

		}

		private List<Kiosk.Menu.Addon> MainItemFamilyMealAddOns(IEnumerable<ComboMealItems> comboMealItems, string mealName, Dictionary<string, int> mapSkuToVariantId = default!)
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
					if (x.IsMainItem || x.IsMainGroup)
					{
						total += (decimal?)x.ComboMealItems.FirstOrDefault().ComboPrices?.FirstOrDefault()?.FormattedPrice ?? 0;
					}
					else
					{
						if(x.IsMegaKingBox)
						{
							total += x.ComboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price ?? 0;
						}
						else
						{
							total += (decimal?)x.ComboMealItems.FirstOrDefault(item => item.IsDefault)?.ComboPrices?.FirstOrDefault()?.Price ?? 0;
						}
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
					if(group.Name == TSConstants.FriesSmall)
					{
						totalFamilyMeal += group.ComboMealItems?.FirstOrDefault(item => item.IsDefault)?.ComboPrices?.FirstOrDefault()?.FormattedPrice * group.Count ?? 0;
					}
					else
					{
						totalFamilyMeal += group.ComboMealItems.FirstOrDefault(item => item.IsMediumDefault && group.Name != TSConstants.SmallFries).ComboPrices
						.FirstOrDefault().FormattedPrice * group.Count;
					}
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
				menuSection.items = menuSection.items.OrderBy(item => item.orderindex).ToList();
				kioskMenu.sections.Add(menuSection);
				kioskMenu.sections.ForEach(x => x.id = _uniqueNumberGenerator.Next());
			}
		}


		public decimal? FindLowestDefaultPrice(IEnumerable<ComboMealItems> comboMealItems)
		{
			return comboMealItems
					.Where(item => item.Tags != null && item.Tags.Any(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase)))
					.Select(item => new
					{
						Item = item,
						DefaultTagNumber = item.Tags
							.Where(tag => tag.StartsWith(TSConstants.Default, StringComparison.OrdinalIgnoreCase))
							.Select(tag => int.TryParse(tag.Substring(TSConstants.Default.Length).Trim(), out var n) ? n : int.MaxValue)
							.Min()
					})
					.OrderBy(x => x.DefaultTagNumber)
					.Select(x => x.Item.ComboPrices?.FirstOrDefault()?.Price)
					.FirstOrDefault() ?? comboMealItems?.FirstOrDefault()?.ComboPrices?.FirstOrDefault()?.Price;
		}


		private string BeverageTypeIdentifier(List<string> drinkTags)
		{
			if (drinkTags is not null)
			{
				var secondTag = drinkTags.OrderBy(x => x).Where(x => x.StartsWith("02")).FirstOrDefault() ?? drinkTags.FirstOrDefault();
				var strippedTag = secondTag is not null ? Regex.Replace(secondTag, @"[\d-]", "") : string.Empty;
				return strippedTag switch
				{
					Constants.HotBeverage or Constants.Breakfast
						or Constants.EspressoBeverage => "H",
					Constants.ColdBeverage => "C",
					Constants.ShakeBeverage => "S",
					_ => ""
				};
			}
			return string.Empty;
		}

	}
}
