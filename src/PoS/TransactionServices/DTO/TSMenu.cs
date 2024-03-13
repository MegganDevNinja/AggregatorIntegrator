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
		public List<Section> Section { get; set; }
	}

	public class Section
	{
		public string Title { get; set; } = default!;
	}
}
