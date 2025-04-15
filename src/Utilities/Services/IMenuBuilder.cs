using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CSharpFunctionalExtensions;
using PoS.TransactionServices.DTO;
using PoS.TransactionServices.Menus;

namespace Utilities.Services
{
	public interface IMenuBuilder
	{
		Task<Result<IMenuBuilder>> GetMenuFromTS(string locRef, string rvcRef);
		IMenuBuilder PopulateMenuSections();

		IMenuBuilder MapMenuItemsToMenuSections();
		IMenuBuilder PopulateComboMeals();
		TSMenu Build();

	}
}
