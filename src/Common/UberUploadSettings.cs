using System.Collections.Generic;

namespace Common
{
	public class UberUploadSettings
	{
		public List<UberMenuDetail> MenuDetail { get; set; }
		public List<TSMenuDetail> TSMenuDetail { get; set; } = new List<TSMenuDetail>();
		public string LtdMenuStartTime { get; set; }
		public string LtdMenuEndTime { get; set; }
		public string FullMenuStartTime { get; set; }
		public string FullMenuEndTime { get; set; }
		public List<string> DaysOfWeek { get; set; }

	}
}
