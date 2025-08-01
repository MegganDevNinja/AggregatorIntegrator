using PoS.TransactionServices.DTO;
using UberEats.Menu;
using Utilities;

public interface IVariantCreationStrategy
{
	string Name { get; }
}

public interface ISingleVariantCreationStrategy : IVariantCreationStrategy
{
	Variant Create(ComboMeals1 comboMeal, Price_Info priceInfo);
}

public interface IVariantListCreationStrategy : IVariantCreationStrategy
{
	List<Variant> Create(ComboMeals1 comboMeal, Price_Info? priceInfo = default!);
}
