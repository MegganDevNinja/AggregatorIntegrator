using System;

namespace MrD.Auth
{
	internal record Token
	{
		public Token(string bearer, int secondsToExpire)
		{
			Bearer = bearer;
			Expires = DateTime.Now.AddSeconds(secondsToExpire);
		}

		public DateTime Expires { get; init; }
		public string Bearer { get; init; } = string.Empty;
	}
}
