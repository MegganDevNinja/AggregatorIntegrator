
namespace Utilities
{
	internal class UniqueId
	{
		internal int lastNumber = 100000;

		public GetNext Next 
		{
			get
			{
				return new GetNext(this);
			}
		}


		internal class GetNext
		{
			internal UniqueId _uniqueId;
			public GetNext(UniqueId uniqueId) 
			{ 
				_uniqueId= uniqueId;
			}

			public static implicit operator string(GetNext current)
			{
				return current._uniqueId.lastNumber++.ToString();
			}

			public static implicit operator int(GetNext current)
			{
				return current._uniqueId.lastNumber++;
			}
		}
	}
}
