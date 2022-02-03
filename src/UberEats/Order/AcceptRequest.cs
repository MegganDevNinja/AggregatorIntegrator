namespace UberEats.Order
{
    internal class AcceptRequest
    {
        public string reason { get; set; }
        public int pickup_time { get; set; }
        public string external_reference_id { get; set; }
        public Fields_Relayed fields_relayed { get; set; }

        public class Fields_Relayed
        {
            public bool order_special_instructions { get; set; }
            public bool promotions { get; set; }
        }
    }
}
