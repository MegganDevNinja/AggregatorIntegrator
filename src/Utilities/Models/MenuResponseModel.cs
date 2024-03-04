using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Utilities.Models
{
	public class MenuResponseModel
	{
		public string MenuType { get; set; } = default!;
		public string MenuId { get; set; } = default!;
		public string Error { get; set; } = default!;
		public string Message { get; set; } = default!;
	}
}
