using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PoS.TransactionServices.DTO;

namespace PoS.TransactionServices.Menus
{

	public class MenuResponse
	{
		public string orgShortName { get; set; }
		public string locRef { get; set; }
		public int rvcRef { get; set; }
		public string menuId { get; set; }
		public string name { get; set; }
		public string description { get; set; }
		public List<MenuItem> menuItems { get; set; }
		public List<ComboMeal> comboMeals { get; set; }
		public List<CondimentItem> condimentItems { get; set; }
		public List<CondimentGroup> condimentGroups { get; set; }
		public List<FamilyGroup> familyGroups { get; set; }
		public List<Allergen> allergens { get; set; }
		public string title { get; set; }
		public string status { get; set; }
		public string detail { get; set; }
	}

	public class MenuItem
	{
		public string menuItemId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public int menuItemRef { get; set; }
		public int count { get; set; }
		public List<Price> prices { get; set; }
		public int familyGroupRef { get; set; }
		public List<Definition> definitions { get; set; }
		public List<string> dietaryInformation { get; set; }
		public List<string> tags { get; set; }
		public List<TagGroup> tagGroups { get; set; }
	}

	public class Definition
	{
		public int definitionSequence { get; set; }
		public Dictionary<string, string> name { get; set; }
		public Dictionary<string, string> name2 { get; set; }
		public List<Slu> slus { get; set; }
		public int taxClassRef { get; set; }
		public List<Price> prices { get; set; }
		public List<DefaultCondiment> defaultCondiments { get; set; }
		public List<CondimentGroupRule> condimentGroupRules { get; set; }
		public Dictionary<string, string> consumerName { get; set; }
		public Dictionary<string, string> consumerDescription { get; set; }
		public List<Image> images { get; set; }
		public Dictionary<string, string> consumerAdvisoryText { get; set; }
		public List<string> allergens { get; set; }
		public List<NutritionalData> nutritionalData { get; set; }
		public List<string> options { get; set; }
		public List<string> tags { get; set; }
		public List<TagGroup> tagGroups { get; set; }
		public Dictionary<string, string> extensions { get; set; }
	}

	public class Slu
	{
		public int sluNumber { get; set; }
		public int sluId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public List<Image> images { get; set; }
	}

	public class Image
	{
		public string index { get; set; }
		public string url { get; set; }
		public string altText { get; set; }
		public string description { get; set; }
		public bool isCloudImage { get; set; }
		public string size { get; set; }
	}

	public class Price
	{
		public int priceSequence { get; set; }
		public decimal price { get; set; }
	}

	public class DefaultCondiment
	{
		public int condimentRef { get; set; }
		public int quantity { get; set; }
	}

	public class CondimentGroupRule
	{
		public int condimentGroupRef { get; set; }
		public int minimumCount { get; set; }
		public int maximumCount { get; set; }
	}

	public class NutritionalData
	{
		public string nutritionalItemId { get; set; }
		public double value { get; set; }
		public string unitOfMeasure { get; set; }
		public Dictionary<string, string> name { get; set; }
	}

	public class TagGroup
	{
		public string id { get; set; }
		public List<string> tags { get; set; }
	}

	public class ComboMeal
	{
		public int comboMealId { get; set; }
		public string name { get; set; }
		public int menuItemRef { get; set; }
		public List<ComboGroup> comboGroups { get; set; }
		public bool isMainGroup { get; set; }
	}

	public class ComboGroup
	{
		public int comboGroupId { get; set; }
		public string name { get; set; }
		public int count { get; set; }
		public bool isMainGroup { get; set; }
		public List<Price> prices { get; set; }
		public List<MenuItem> menuItems { get; set; }
	}

	public class CondimentItem
	{
		public Dictionary<string, string> name { get; set; }
		public int condimentId { get; set; }
		public int familyGroupRef { get; set; }
		public List<Definition> definitions { get; set; }
		public List<string> dietaryInformation { get; set; }
		public List<string> tags { get; set; }
		public List<TagGroup> tagGroups { get; set; }
	}

	public class CondimentGroup
	{
		public int condimentGroupId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public List<int> condimentItemRefs { get; set; }
		public Dictionary<string, string> consumerName { get; set; }
		public Dictionary<string, string> consumerDescription { get; set; }
		public List<Image> images { get; set; }
	}

	public class FamilyGroup
	{
		public int familyGroupItemId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public Dictionary<string, string> consumerName { get; set; }
		public Dictionary<string, string> consumerDescription { get; set; }
		public List<Image> images { get; set; }
	}

	public class Allergen
	{
		public string allergenId { get; set; }
		public Dictionary<string, string> name { get; set; }
	}


}
