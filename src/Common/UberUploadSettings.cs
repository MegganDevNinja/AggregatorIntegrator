using System.Collections.Generic;

namespace Common
{
	public class UberUploadSettings
	{
		public List<UberMenuDetail> MenuDetail { get; set; } = new List<UberMenuDetail>();
		public List<TSMenuDetail> TSMenuDetail { get; set; } = new List<TSMenuDetail>();
		public string LtdMenuStartTime { get; set; } = string.Empty;
		public string LtdMenuEndTime { get; set; } = string.Empty;
		public string FullMenuStartTime { get; set; } = string.Empty;
		public string FullMenuEndTime { get; set; } = string.Empty;
		public List<string> DaysOfWeek { get; set; } = new List<string>();

	}
}
