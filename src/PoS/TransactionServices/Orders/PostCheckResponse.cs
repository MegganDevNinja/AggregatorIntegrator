using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices.Orders
{
	public class PostCheckResponse
	{
		public ResponseHeader Header { get; set; }
		public NotificationOptions NotificationOptions { get; set; }
		public List<CheckNotification> CheckNotifications { get; set; }
		public List<MenuItem> MenuItems { get; set; }
		public List<ComboMeal> ComboMeals { get; set; }
		public List<Discount> Discounts { get; set; }
		public List<ServiceCharge> ServiceCharges { get; set; }
		public List<Extension> Extensions { get; set; }
		public List<Tax> Taxes { get; set; }
		public List<Tender> Tenders { get; set; }
		public Totals Totals { get; set; }
	}

	public class ResponseHeader
	{
		public string orgShortName { get; set; }
		public string locRef { get; set; }
		public int rvcRef { get; set; }
		public string checkRef { get; set; }
		public string idempotencyId { get; set; }
		public int checkNumber { get; set; }
		public string checkName { get; set; }
		public int checkEmployeeRef { get; set; }
		public int orderTypeRef { get; set; }
		public string tableName { get; set; }
		public int tableGroupNumber { get; set; }
		public DateTime openTime { get; set; }
		public DateTime fireTime { get; set; }
		public DateTime pickupTime { get; set; }
		public int guestCount { get; set; }
		public string language { get; set; }
		public bool isTrainingCheck { get; set; }
		public List<string> informationLines { get; set; }
		public string paymentStoreId { get; set; }
		public string status { get; set; }
	}

	public class NotificationOptions
	{
		public bool enabled { get; set; }
		public string url { get; set; }
		public string keyId { get; set; }
		public string key { get; set; }
	}

	public class CheckNotification
	{
		public MessageType messageType { get; set; }
		public Resource resource { get; set; }
		public Data data { get; set; }
	}

	public class MessageType
	{
		public string id { get; set; }
	}

	public class Resource
	{
		public string orgShortName { get; set; }
		public string locRef { get; set; }
		public string rvcRef { get; set; }
		public string checkRef { get; set; }
		public string menuId { get; set; }
	}

	public class Data
	{
	}

	public class MenuItem
	{
		public int menuItemId { get; set; }
		public int definitionSequence { get; set; }
		public string name { get; set; }
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public int priceSequence { get; set; }
		public decimal total { get; set; }
		public int seat { get; set; }
		public string referenceText { get; set; }
		public decimal surcharge { get; set; }
		public List<ItemDiscount> itemDiscounts { get; set; }
		public List<Condiment> condiments { get; set; }
		public List<Extension> extensions { get; set; }
	}

	public class ItemDiscount
	{
		public int discountId { get; set; }
		public string name { get; set; }
		public int seat { get; set; }
		public string referenceText { get; set; }
		public decimal total { get; set; }
		public bool isAutomatic { get; set; }
		public List<Extension> extensions { get; set; }
	}

	public class Condiment
	{
		public int condimentId { get; set; }
		public int definitionSequence { get; set; }
		public string name { get; set; }
		public int quantity { get; set; }
		public decimal unitPrice { get; set; }
		public int priceSequence { get; set; }
		public decimal total { get; set; }
		public int seat { get; set; }
		public string referenceText { get; set; }
		public decimal surcharge { get; set; }
		public List<ItemDiscount> itemDiscounts { get; set; }
	}

	public class Extension
	{
		public string displayName { get; set; }
		public string appName { get; set; }
		public string dataName { get; set; }
		public string dataType { get; set; }
		public string data { get; set; }
		public List<string> options { get; set; }
	}

	public class ComboMeal
	{
		public int comboMealId { get; set; }
		public int seat { get; set; }
		public MenuItem comboItem { get; set; }
		public MenuItem mainItem { get; set; }
		public List<MenuItem> sideItems { get; set; }
		public List<Extension> extensions { get; set; }
	}

	public class Discount
	{
		public int discountId { get; set; }
		public string name { get; set; }
		public int seat { get; set; }
		public string referenceText { get; set; }
		public decimal total { get; set; }
		public bool isAutomatic { get; set; }
		public List<Extension> extensions { get; set; }
	}

	public class ServiceCharge
	{
		public int serviceChargeId { get; set; }
		public string name { get; set; }
		public decimal total { get; set; }
		public int seat { get; set; }
		public string referenceText { get; set; }
		public List<Extension> extensions { get; set; }
	}

	public class Tax
	{
		public string taxRateId { get; set; }
		public string name { get; set; }
		public decimal total { get; set; }
	}

	public class Tender
	{
		public int tenderId { get; set; }
		public string name { get; set; }
		public decimal total { get; set; }
		public decimal chargedTipTotal { get; set; }
		public string referenceText { get; set; }
		public PaymentData paymentData { get; set; }
		public List<Extension> extensions { get; set; }
	}

	public class PaymentData
	{
		public string type { get; set; }
		public Data data { get; set; }
	}

	public class Totals
	{
		public decimal subtotal { get; set; }
		public decimal subtotalDiscountTotal { get; set; }
		public decimal autoServiceChargeTotal { get; set; }
		public decimal serviceChargeTotal { get; set; }
		public decimal taxTotal { get; set; }
		public decimal paymentTotal { get; set; }
		public decimal totalDue { get; set; }
	}
}
