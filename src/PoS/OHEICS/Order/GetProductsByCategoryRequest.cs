namespace PoS.OHEICS.Order
{
	internal class GetProductsByCategoryRequest
	{
		public Session session { get; set; } = default!;
		public RequestBody request { get; set; } = default!;

		public class RequestBody
		{
			public object Context { get; set; } = null;

			public int CategoryId { get; set; }
			public int[] SubCategoryId = new int[] { };
		}
	}
}
