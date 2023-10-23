using System;
using System.Runtime.Serialization;

namespace UberEats.Exceptions
{
	[Serializable]
	internal class ForceRetryException : Exception
	{
		public ForceRetryException()
		{
		}

		public ForceRetryException(string? message) : base(message)
		{
		}

		public ForceRetryException(string? message, Exception? innerException) : base(message, innerException)
		{
		}

		protected ForceRetryException(SerializationInfo info, StreamingContext context) : base(info, context)
		{
		}
	}
}
