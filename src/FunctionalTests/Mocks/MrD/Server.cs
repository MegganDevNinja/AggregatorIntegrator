using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Functional.Tests.Mocks.MrD
{
	public class Server : IDisposable
	{
		public readonly WireMockServer MockServer;
		private bool _found = false;
		private Stopwatch _stopwatch = new();

		private readonly List<string> _containsFilters = new();

		public Server()
		{
			MockServer = WireMockServer.Start(5921);
			MockServer.LogEntriesChanged += _server_LogEntriesChanged;
		}

		private void _server_LogEntriesChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
		{
			if (_containsFilters.Any(filter => MockServer.LogEntries.Any(log => log.RequestMessage.Url.Contains(filter))))
			{
				_found = true;
			}
		}
		

		public Task WaitForRequest(string path)
		{
			if (MockServer.LogEntries.Any(x => x.RequestMessage.Url.Contains(path)))
			{
				return Task.CompletedTask;
			}

			_containsFilters.Add(path);
			_stopwatch = Stopwatch.StartNew();
			
			while (!_found && _stopwatch.ElapsedMilliseconds < 12 * 1000)
			{
				Task.Delay(1000);
			}

			if (_stopwatch.ElapsedMilliseconds > 12 * 1000)
			{
				throw new InvalidProgramException("Took to long");
			}

			return Task.CompletedTask;
		}

		public Server WithAuthentication()
		{
			MockServer.Given(Request.Create()
					//.WithPath("/pos/login")
					.UsingPost())
				.RespondWith(Response
					.Create()
					.WithBody(Responses.LoginResponse)
					.WithStatusCode(200));

			return this;
		}

		public Server UpdateNotificationFails()
		{
			MockServer.Given(
					Request.Create()
						.UsingPut()
					)
				.RespondWith(Response.Create()
					.WithStatusCode(HttpStatusCode.InternalServerError));
			return this;
		}

		public Server UpdateNotificationSucceeds()
		{
			MockServer.Given(
					Request.Create()
						.UsingPut()
				)
				.RespondWith(Response.Create()
					.WithBody(Responses.UpdateNotificationResponse)
					.WithStatusCode(HttpStatusCode.OK));
			return this;
		}

		public void Dispose()
		{
			MockServer.Stop();
			MockServer.Dispose();
		}
	}
}
