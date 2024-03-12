using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
		public MenuItem[] menuItems { get; set; }
		public ComboMeal[] comboMeals { get; set; }
		public CondimentItem[] condimentItems { get; set; }
		public CondimentGroup[] condimentGroups { get; set; }
		public FamilyGroup[] familyGroups { get; set; }
		public Allergen[] allergens { get; set; }
		public string title { get; set; }
		public string status { get; set; }
		public string detail { get; set; }
	}

	public class MenuItem
	{
		public Dictionary<string, string> name { get; set; }
		public int menuItemId { get; set; }
		public int familyGroupRef { get; set; }
		public Definition[] definitions { get; set; }
		public string[] dietaryInformation { get; set; }
		public string[] tags { get; set; }
		public TagGroup[] tagGroups { get; set; }
	}

	public class Definition
	{
		public int definitionSequence { get; set; }
		public Dictionary<string, string> name { get; set; }
		public Dictionary<string, string> name2 { get; set; }
		public Slu[] slus { get; set; }
		public int taxClassRef { get; set; }
		public Price[] prices { get; set; }
		public DefaultCondiment[] defaultCondiments { get; set; }
		public CondimentGroupRule[] condimentGroupRules { get; set; }
		public Dictionary<string, string> consumerName { get; set; }
		public Dictionary<string, string> consumerDescription { get; set; }
		public Image[] images { get; set; }
		public Dictionary<string, string> consumerAdvisoryText { get; set; }
		public string[] allergens { get; set; }
		public NutritionalData[] nutritionalData { get; set; }
		public string[] options { get; set; }
		public string[] tags { get; set; }
		public TagGroup[] tagGroups { get; set; }
		public Dictionary<string, string> extensions { get; set; }
	}

	public class Slu
	{
		public int sluNumber { get; set; }
		public int sluId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public Image[] images { get; set; }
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
		public string name { get; set; }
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
		public string[] tags { get; set; }
	}

	public class ComboMeal
	{
		public int comboMealId { get; set; }
		public string name { get; set; }
		public int menuItemRef { get; set; }
		public ComboGroup[] comboGroups { get; set; }
	}

	public class ComboGroup
	{
		public int comboGroupId { get; set; }
		public string name { get; set; }
		public int count { get; set; }
		public bool isMainGroup { get; set; }
		public Price[] prices { get; set; }
		public MenuItem[] menuItems { get; set; }
	}

	public class CondimentItem
	{
		public Dictionary<string, string> name { get; set; }
		public int condimentId { get; set; }
		public int familyGroupRef { get; set; }
		public Definition[] definitions { get; set; }
		public string[] dietaryInformation { get; set; }
		public string[] tags { get; set; }
		public TagGroup[] tagGroups { get; set; }
	}

	public class CondimentGroup
	{
		public int condimentGroupId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public int[] condimentItemRefs { get; set; }
		public Dictionary<string, string> consumerName { get; set; }
		public Dictionary<string, string> consumerDescription { get; set; }
		public Image[] images { get; set; }
	}

	public class FamilyGroup
	{
		public int familyGroupItemId { get; set; }
		public Dictionary<string, string> name { get; set; }
		public Dictionary<string, string> consumerName { get; set; }
		public Dictionary<string, string> consumerDescription { get; set; }
		public Image[] images { get; set; }
	}

	public class Allergen
	{
		public string allergenId { get; set; }
		public Dictionary<string, string> name { get; set; }
	}


}
