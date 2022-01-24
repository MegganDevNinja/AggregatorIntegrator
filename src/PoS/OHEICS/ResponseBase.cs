using Newtonsoft.Json;

namespace PoS.OHEICS
{
    public abstract class ResponseBase<T>
    {
        [JsonProperty("D")]
        public ResponseBody Body { get; set; }

        public class ResponseBody
        {
            public bool IsSuccess { get; set; }
            public string ErrorMessage { get; set; }
            public virtual T Data { get; set; }
        }
    }
}
