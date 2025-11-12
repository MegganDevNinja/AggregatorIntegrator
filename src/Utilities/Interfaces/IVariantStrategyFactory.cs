using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utilities.Interfaces
{
	public interface IVariantStrategyFactory
	{
		IEnumerable<T> GetStrategies<T>() where T : IVariantCreationStrategy;
		T? GetStrategy<T>(string name) where T : IVariantCreationStrategy;

	}
}
