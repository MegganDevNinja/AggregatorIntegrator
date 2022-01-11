using Common;
using System.Net.Http;
using System.Threading.Tasks;

namespace MrD
{
    public class MrDService
    {
        private readonly HttpClient _httpClient;
        public MrDService(IHttpClientFactory clientFactory)
        {
            _httpClient = clientFactory.CreateClient(Constants.MrDClient);
        }

        public async Task CheckHealth()
        {
            var response = await _httpClient.GetAsync(Urls.Health);
            if (response.IsSuccessStatusCode)
            {

            }
        }
    }
}
