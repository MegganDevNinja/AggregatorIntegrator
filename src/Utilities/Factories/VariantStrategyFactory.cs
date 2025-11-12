using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Common;
using Utilities.Interfaces;
using Utilities.Strategies;

namespace Utilities.Factories
{
	public class VariantStrategyFactory : IVariantStrategyFactory
	{

		private readonly IEnumerable<IVariantCreationStrategy> _strategies;

		public VariantStrategyFactory(IEnumerable<IVariantCreationStrategy> strategies)
		{
			_strategies = strategies;
		}

		public IEnumerable<T> GetStrategies<T>() where T : IVariantCreationStrategy
			=> _strategies.OfType<T>();

		public T? GetStrategy<T>(string name) where T : IVariantCreationStrategy
			=> _strategies.OfType<T>().FirstOrDefault(s => s.Name == name);
	}
}
