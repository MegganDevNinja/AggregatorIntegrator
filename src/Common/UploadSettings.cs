// Copyright (c) Haefele Software. All rights reserved.

using System.Collections.Generic;

namespace Common
{
	public class UploadSettings
	{
		public ApiClientSettings Api { get; set; } = new ApiClientSettings();

		public List<MenuDetail> MenuDetail { get; set; } = new List<MenuDetail>();

		public List<TSMenuDetail> TSMenuDetail { get; set; } = new List<TSMenuDetail>();

		public List<string> FeaturedItems { get; set; } = new();

		public string RecurrenceRule { get; set; }

		public int LtdMenuStartHour { get; set; }

		public int LtdMenuStartMinute { get; set; }

		public int LtdMenuEndHour { get; set; }

		public int LtdMenuEndMinute { get; set; }
		public int FullMenuStartHour { get; set; }
		public int FullMenuStartMinute { get; set; }
		public int FullMenuEndHour { get; set; }
		public int FullMenuEndMinute { get; set; }

		public Dictionary<string, string> PropertyBag { get; set; } = new Dictionary<string, string>();
	}
}
