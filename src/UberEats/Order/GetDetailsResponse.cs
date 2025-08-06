using System;
using System.Globalization;
using System.Linq;

namespace UberEats.Order
{
	public class GetDetailsResponse
    {
        public string id { get; set; } = default!;
		public string display_id { get; set; } = default!;
		public string external_reference_id { get; set; } = default!;
		public string current_state { get; set; } = default!;
		public Store store { get; set; } = default!;
		public Eater eater { get; set; } = default!;
		public Eater[] eaters { get; set; } = default!;
		public Cart cart { get; set; } = default!;
		public Payment payment { get; set; } = default!;
		public DateTime placed_at { get; set; }
        public DateTime estimated_ready_for_pickup_at { get; set; }
        public string type { get; set; } = default!;
		public string brand { get; set; } = default!;
		public Delivery[] deliveries { get; set; } = default!;
	}

    public class Store
    {
		public string id { get; set; } = default!;
        public string store_id { get; set; } = default!;
		public string name { get; set; } = default!;
		public string external_reference_id { get; set; } = default!;
		public string integrator_store_id { get; set; } = default!;
		public string merchant_store_id { get; set; } = default!;
	}

    public class Eater
    {
        public string id { get; set; } = default!;
		public string first_name { get; set; } = default!;
		public string phone { get; set; } = default!;
		public string phone_code { get; set; } = default!;
	}

    public class Cart
    {
        public Item[] items { get; set; } = default!;
		public Fulfillment_Issues[] fulfillment_issues { get; set; } = default!;
		public string special_instructions { get; set; } = default!;
	}

    public class Item
    {
        public string id { get; set; } = default!;
		public string instance_id { get; set; } = default!;
		public string title { get; set; } = default!;
		public string external_data { get; set; } = default!;
		public int quantity { get; set; }
        public Price price { get; set; } = default!;
		public Selected_Modifier_Groups[] selected_modifier_groups { get; set; } = default!;
		public string eater_id { get; set; } = default!;
		public string special_instructions { get; set; } = default!;
	}

    public class Price
    {

		public Price(Unit_Price unitPrice)
		{
			unit_price = unitPrice;
		}

        public Unit_Price unit_price { get; set; } = default!;
		public Total_Price total_price { get; set; } = default!;
		public Base_Unit_Price base_unit_price { get; set; } = default!;
		public Base_Total_Price base_total_price { get; set; } = default!;
		public Unit_Price UnitPrice { get; }
	}

    public class Unit_Price
    {
		public Unit_Price(decimal amount)
		{
			this.amount = amount;
		}
        
		public decimal amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
		public string StrippedAmount => new string(formatted_amount
								.Replace("ZAR", "")
								.Replace("R", "")
								.Replace('\u00A0', ' ')  // non-breaking space invisible character
								.Trim()
								.Where(c => char.IsDigit(c) || c == ',' || c == '.' || c == ' ')
								.ToArray())
								.Replace(" ", "")
								.Replace(',', '.');

		public decimal FormattedAmount => decimal.Parse(StrippedAmount, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
	}

    public class Total_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;

		public string StrippedAmount => new string(formatted_amount
								.Replace("ZAR", "")
								.Replace("R", "")
								.Replace('\u00A0', ' ')  // non-breaking space invisible character
								.Trim()
								.Where(c => char.IsDigit(c) || c == ',' || c == '.' || c == ' ')
								.ToArray())
								.Replace(" ", "")
								.Replace(',', '.');

		public decimal FormattedAmount => decimal.Parse(StrippedAmount, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

	}

	public class Base_Unit_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
		public string StrippedAmount => new string(formatted_amount
								.Replace("ZAR", "")
								.Replace("R", "")
								.Replace('\u00A0', ' ')  // non-breaking space invisible character
								.Trim()
								.Where(c => char.IsDigit(c) || c == ',' || c == '.' || c == ' ')
								.ToArray())
								.Replace(" ", "")
								.Replace(',', '.');

		public decimal FormattedAmount => decimal.Parse(StrippedAmount, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
	}

    public class Base_Total_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
		public string StrippedAmount => new string(formatted_amount
								.Replace("ZAR", "")
								.Replace("R", "")
								.Replace('\u00A0', ' ')  // non-breaking space invisible character
								.Trim()
								.Where(c => char.IsDigit(c) || c == ',' || c == '.' || c == ' ')
								.ToArray())
								.Replace(" ", "")
								.Replace(',', '.');

		public decimal FormattedAmount => decimal.Parse(StrippedAmount, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
	}

    public class Selected_Modifier_Groups
    {
		public Selected_Modifier_Groups(Selected_Items[] selectedItems)
		{
			selected_items = selectedItems;
		}

		public string id { get; set; } = default!;
		public string title { get; set; } = default!;
		public string external_data { get; set; } = default!;
		public Selected_Items[] selected_items { get; set; } = default!;
		public Removed_Items[] removed_items { get; set; } = default!;
	}

    public class Selected_Items
    {
		public Selected_Items()
		{
				
		}
		public Selected_Items(string externalData, string title, Price price, int quantity, bool isMealMainItem)
		{
			external_data = externalData;
			this.title = title;
			this.price = price;
			this.quantity = quantity;
			IsMealMainItem = isMealMainItem;
		}

        public string id { get; set; } = default!;
		public string title { get; set; } = default!;
		public string external_data { get; set; } = default!;
		public int quantity { get; set; }
        public Price price { get; set; } = default!;
		public int default_quantity { get; set; }
		public Selected_Modifier_Groups[] selected_modifier_groups { get; set; } = default!;
		public bool IsMainItem(string mealTitle, string id = "") => title.ToLower().Contains("meal")
			|| title.ToLower().Contains("king box")
			|| title.ToLower().Contains("nuggets") && !mealTitle.ToLower().Contains("king size")
			|| title.ToLower().Contains("wings") && !mealTitle.ToLower().Contains("king box")
			|| title.ToLower().Contains("bites")
			|| title.ToLower().Contains("chicken burger") || title.ToLower().Contains("cheeseburger") && mealTitle.ToLower().Contains("king size") 
			&& id.Contains("King Cheese/ Chicken Burger");
		public bool IsMealMainItem { get; set; }

	}

    public class Removed_Items
    {
        public string id { get; set; } = default!;
		public string title { get; set; } = default!;
		public string external_data { get; set; } = default!;
		public int quantity { get; set; }
        public Price price { get; set; } = default!;
		public int default_quantity { get; set; }
    }

    public class Fulfillment_Issues
    {
        public string fulfillment_issue_type { get; set; } = default!;
		public string fulfillment_action_type { get; set; } = default!;
		public Root_Item root_item { get; set; } = default!;
		public Item_Availability_Info item_availability_info { get; set; } = default!;
	}

    public class Root_Item
    {
        public string id { get; set; } = default!;
		public string instance_id { get; set; } = default!;
		public string title { get; set; } = default!;
		public string external_data { get; set; } = default!;
		public int quantity { get; set; }
        public Fulfillment_Action fulfillment_action { get; set; } = default!;
	}

    public class Fulfillment_Action
    {
        public string fulfillment_action_type { get; set; } = default!;
	}

    public class Item_Availability_Info
    {
        public int items_requested { get; set; }
        public int items_available { get; set; }
    }

    public class Payment
    {
        public Charges charges { get; set; } = default!;
		public Accounting accounting { get; set; } = default!;
	}

    public class Charges
    {
        public Total total { get; set; } = default!;
		public Sub_Total sub_total { get; set; } = default!;
		public Tax tax { get; set; } = default!;
		public Total_Fee total_fee { get; set; } = default!;
	}

    public class Total
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
	}

    public class Sub_Total
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
	}

    public class Tax
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
	}

    public class Total_Fee
    {
        public int amount { get; set; }
        public string currency_code { get; set; } = default!;
		public string formatted_amount { get; set; } = default!;
	}

    public class Accounting
    {
        public Taxremittance taxRemittance { get; set; } = default!;
	}

    public class Taxremittance
    {
        public Tax1 tax { get; set; } = default!;
		public object totalFeeTax { get; set; } = default!;
		public object deliveryFeeTax { get; set; } = default!;
		public object smallOrderFeeTax { get; set; } = default!;
	}

    public class Tax1
    {
        public Uber[] uber { get; set; } = default!;
		public object restaurant { get; set; } = default!;
		public object courier { get; set; } = default!;
		public object eater { get; set; } = default!;
	}

    public class Uber
    {
        public Value value { get; set; } = default!;
	}

    public class Value
    {
        public int amount { get; set; }
        public string currencyCode { get; set; } = default!;
		public string formattedAmount { get; set; } = default!;
	}

    public class Delivery
    {
        public string id { get; set; } = default!;
		public string first_name { get; set; } = default!;
		public Vehicle vehicle { get; set; } = default!;
		public string picture_url { get; set; } = default!;
		public DateTime estimated_pickup_time { get; set; }
        public string current_state { get; set; } = default!;
		public string phone { get; set; } = default!;
		public string phone_code { get; set; } = default!;
	}

    public class Vehicle
    {
        public string make { get; set; } = default!;
		public string model { get; set; } = default!;
		public string license_plate { get; set; } = default!;
	}
}
