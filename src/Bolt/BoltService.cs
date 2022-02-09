using Bolt.Order;
using Common;
using CSharpFunctionalExtensions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;

namespace Bolt
{
    public class BoltService
    {
        private readonly HttpClient _httpClient;
        private readonly Settings _settings;

        public BoltService(IHttpClientFactory clientFactory, IOptions<Settings> options)
        {
            _settings = options.Value;
            _httpClient = clientFactory.CreateClient(Constants.BoltClient);
            _httpClient.DefaultRequestHeaders.Add("x-external-integrator-id", _settings.BoltIntegratorId);
        }

        public Result RejectOrder()
        {
            var rejectOrder = new RejectOrderRequest();

            var data = JsonConvert.SerializeObject(rejectOrder);
            var signature = Encoding.UTF8.GetBytes(data);
            var secretKeyBytes = Convert.FromBase64String(_settings.BoltSecretKey);
            using var hmac = new HMACSHA256(secretKeyBytes);
            var signatureBytes = hmac.ComputeHash(signature);
            var payload = Convert.ToBase64String(signatureBytes);

            _httpClient.DefaultRequestHeaders.Add("x-server-authorization-hmac-sha256", payload);

            return Result.Success();
        }

        public Result AcceptOrder()
        {
            return Result.Success();
        }
    }
}
