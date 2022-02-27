namespace UberEats.Order
{
    internal class AcceptRequest
    {
        public string reason { get; set; } = default!;
		public int pickup_time { get; set; } = default!;
		public string external_reference_id { get; set; } = default!;
		public Fields_Relayed fields_relayed { get; set; } = default!;

		public class Fields_Relayed
        {
            public bool order_special_instructions { get; set; }
            public bool promotions { get; set; }
        }
    }
}
