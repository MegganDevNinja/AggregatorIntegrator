using System;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Functional.Tests.Mocks.PoS
{
    public class Server : IDisposable
    {
        private readonly WireMockServer _server;

        public Server()
        {
            _server = WireMockServer.Start(5943);
        }

        public Server WithStartSession()
        {
            _server.Given(Request.Create()
                    .WithPath("/SecurityServiceREST.svc/json/startsession")
                    .UsingPost())
                .RespondWith(Response
                    .Create()
                    .WithBody(Responses.StartSessionResponse)
                    .WithStatusCode(200));

            return this;
        }

        public Server WithGetCategoryAndStartOrder()
        {
            _server.Given(Request.Create()
                    .WithPath("/OrderServiceREST.svc/json/GetCategoryAndStartOrder")
                    .UsingPost())
                .RespondWith(Response
                    .Create()
                    .WithBody(Responses.GenericSuccessResponse)
                    .WithStatusCode(200));
            return this;
        }

        public Server WithGetBasketAddProduct()
        {
            _server.Given(Request.Create()
                    .WithPath("/OrderServiceREST.svc/json/GetBasketAddProduct")
                    .UsingPost())
                .RespondWith(Response
                    .Create()
                    .WithBody(Responses.GenericSuccessResponse)
                    .WithStatusCode(200));
            return this;
        }

        public Server WithCalculateTotal()
        {
            _server.Given(Request.Create()
                    .WithPath("/PaymentServiceREST.svc/json/CalculateTotal")
                    .UsingPost())
                .RespondWith(Response
                    .Create()
                    .WithBody(Responses.CalculateTotalResponse)
                    .WithStatusCode(200));
            return this;
        }

        public Server WithPlaceOrder()
        {
            _server.Given(Request.Create()
                    .WithPath("/PaymentServiceREST.svc/json/PlaceOrder")
                    .UsingPost())
                .RespondWith(Response
                    .Create()
                    .WithBody(Responses.GenericSuccessResponse)
                    .WithStatusCode(200));
            return this;
        }

        public void Dispose()
        {
			_server.Stop();
	        _server.Dispose();
        }
    }
}
