using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;

namespace PoS.TransactionServices.DTO
{
	public class TSMenu
	{
		public List<Section> Section { get; set; } = new();
	}

	public class Section
	{
		public string Title { get; set; } = default!;
		public List<string> ItemNames { get; set; } = new();
	}
}
