using System.Collections.Generic;

namespace Common
{
	public class UberUploadSettings
	{
		public List<UberMenuDetail> MenuDetail { get; set; }
		public List<TSMenuDetail> TSMenuDetail { get; set; } = new List<TSMenuDetail>();
	}
}
