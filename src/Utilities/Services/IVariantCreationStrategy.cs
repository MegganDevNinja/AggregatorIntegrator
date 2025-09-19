using PoS.TransactionServices.DTO;
using Utilities;
using MrD.Menu;
using UberEats.Menu;
using Kiosk.Menu;

public interface IVariantCreationStrategy
{
	string Name { get; }
}

public interface ISingleVariantCreationStrategy : IVariantCreationStrategy
{
	UberEatsVariant Create(TSComboMeals comboMeal, Price_Info priceInfo, bool petBottleStore = false);
	MrDVariant Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? menu = default!, bool petBottleStore = false);
	KioskVariant Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? menu = default!, 
		List<Kiosk.Menu.OptionReference> options = default!);
}

public interface IVariantListCreationStrategy : IVariantCreationStrategy
{
	List<UberEatsVariant> Create(TSComboMeals comboMeal, Price_Info? priceInfo = default!, bool petBottleStore = false);
	List<MrDVariant> Create(TSComboMeals comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu menu = default!, bool petBottleStore = false);
	List<KioskVariant> Create(TSComboMeals comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu menu = default!, 
		List<Kiosk.Menu.OptionReference> options = default!);
}
