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
	UberEatsVariant Create(ComboMeals1 comboMeal, Price_Info priceInfo);
	MrDVariant Create(ComboMeals1 comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu? menu = default!);
	KioskVariant Create(ComboMeals1 comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu? menu = default!, 
		List<Kiosk.Menu.OptionReference> options = default!);
}

public interface IVariantListCreationStrategy : IVariantCreationStrategy
{
	List<UberEatsVariant> Create(ComboMeals1 comboMeal, Price_Info? priceInfo = default!);
	List<MrDVariant> Create(ComboMeals1 comboMeal, List<MrD.Menu.AddOnReference> addons = default!, MrDMenu menu = default!);
	List<KioskVariant> Create(ComboMeals1 comboMeal, List<Kiosk.Menu.AddOnReference> addons = default!, KioskMenu menu = default!, 
		List<Kiosk.Menu.OptionReference> options = default!);
}
