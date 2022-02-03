using System;

namespace UberEats.Order
{
    public class GetDetailsResponse
    {
        public string id { get; set; }
        public string display_id { get; set; }
        public string external_reference_id { get; set; }
        public string current_state { get; set; }
        public Store store { get; set; }
        public Eater eater { get; set; }
        public Eater[] eaters { get; set; }
        public Cart cart { get; set; }
        public Payment payment { get; set; }
        public DateTime placed_at { get; set; }
        public DateTime estimated_ready_for_pickup_at { get; set; }
        public string type { get; set; }
        public string brand { get; set; }
        public Delivery[] deliveries { get; set; }
    }

    public class Store
    {
        public string id { get; set; }
        public string name { get; set; }
        public string external_reference_id { get; set; }
    }

    public class Eater
    {
        public string id { get; set; }
        public string first_name { get; set; }
        public string phone { get; set; }
        public string phone_code { get; set; }
    }

    public class Cart
    {
        public Item[] items { get; set; }
        public Fulfillment_Issues[] fulfillment_issues { get; set; }
    }

    public class Item
    {
        public string id { get; set; }
        public string instance_id { get; set; }
        public string title { get; set; }
        public string external_data { get; set; }
        public int quantity { get; set; }
        public Price price { get; set; }
        public Selected_Modifier_Groups[] selected_modifier_groups { get; set; }
        public string eater_id { get; set; }
        public string special_instructions { get; set; }
    }

    public class Price
    {
        public Unit_Price unit_price { get; set; }
        public Total_Price total_price { get; set; }
        public Base_Unit_Price base_unit_price { get; set; }
        public Base_Total_Price base_total_price { get; set; }
    }

    public class Unit_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Total_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Base_Unit_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Base_Total_Price
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Selected_Modifier_Groups
    {
        public string id { get; set; }
        public string title { get; set; }
        public string external_data { get; set; }
        public Selected_Items[] selected_items { get; set; }
        public Removed_Items[] removed_items { get; set; }
    }

    public class Selected_Items
    {
        public string id { get; set; }
        public string title { get; set; }
        public string external_data { get; set; }
        public int quantity { get; set; }
        public Price price { get; set; }
        public int default_quantity { get; set; }
    }

    public class Removed_Items
    {
        public string id { get; set; }
        public string title { get; set; }
        public string external_data { get; set; }
        public int quantity { get; set; }
        public Price price { get; set; }
        public int default_quantity { get; set; }
    }

    public class Fulfillment_Issues
    {
        public string fulfillment_issue_type { get; set; }
        public string fulfillment_action_type { get; set; }
        public Root_Item root_item { get; set; }
        public Item_Availability_Info item_availability_info { get; set; }
    }

    public class Root_Item
    {
        public string id { get; set; }
        public string instance_id { get; set; }
        public string title { get; set; }
        public string external_data { get; set; }
        public int quantity { get; set; }
        public Fulfillment_Action fulfillment_action { get; set; }
    }

    public class Fulfillment_Action
    {
        public string fulfillment_action_type { get; set; }
    }

    public class Item_Availability_Info
    {
        public int items_requested { get; set; }
        public int items_available { get; set; }
    }

    public class Payment
    {
        public Charges charges { get; set; }
        public Accounting accounting { get; set; }
    }

    public class Charges
    {
        public Total total { get; set; }
        public Sub_Total sub_total { get; set; }
        public Tax tax { get; set; }
        public Total_Fee total_fee { get; set; }
    }

    public class Total
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Sub_Total
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Tax
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Total_Fee
    {
        public int amount { get; set; }
        public string currency_code { get; set; }
        public string formatted_amount { get; set; }
    }

    public class Accounting
    {
        public Taxremittance taxRemittance { get; set; }
    }

    public class Taxremittance
    {
        public Tax1 tax { get; set; }
        public object totalFeeTax { get; set; }
        public object deliveryFeeTax { get; set; }
        public object smallOrderFeeTax { get; set; }
    }

    public class Tax1
    {
        public Uber[] uber { get; set; }
        public object restaurant { get; set; }
        public object courier { get; set; }
        public object eater { get; set; }
    }

    public class Uber
    {
        public Value value { get; set; }
    }

    public class Value
    {
        public int amount { get; set; }
        public string currencyCode { get; set; }
        public string formattedAmount { get; set; }
    }

    public class Delivery
    {
        public string id { get; set; }
        public string first_name { get; set; }
        public Vehicle vehicle { get; set; }
        public string picture_url { get; set; }
        public DateTime estimated_pickup_time { get; set; }
        public string current_state { get; set; }
        public string phone { get; set; }
        public string phone_code { get; set; }
    }

    public class Vehicle
    {
        public string make { get; set; }
        public string model { get; set; }
        public string license_plate { get; set; }
    }
}
