namespace UberEats.Order
{
    public class DenyRequest
    {
        public Reason reason { get; set; }

        public class Reason
        {
            public string explanation { get; set; }
            public string code { get; set; }
            public string[] out_of_stock_items { get; set; }
            public string[] invalid_items { get; set; }
        }
    }
}
