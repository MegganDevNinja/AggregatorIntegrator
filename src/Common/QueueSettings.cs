using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;

namespace Common
{
	public class QueueSettings
	{
		public string Audit { get; set; } = default!;

		public string Monitoring { get; set; } = default!;

		public string Error { get; set; } = default!;

	}
}
