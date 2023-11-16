using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Newtonsoft.Json;

namespace API.Attributes
{
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
	public class UberAuthenticationAttribute : TypeFilterAttribute
	{

		public UberAuthenticationAttribute() : base(typeof(UberAuthFilter))
		{

		}

		private class UberAuthFilter : IActionFilter
		{
			private readonly string _signatureHeader = "X-Uber-Signature";
			private readonly Settings _settings;
			private readonly ILogger<UberAuthFilter> _logger;

			public UberAuthFilter(IOptions<Settings> options, ILogger<UberAuthFilter> logger)
			{
				_settings = options.Value;
				_logger = logger;
			}

			public void OnActionExecuted(ActionExecutedContext context)
			{
			}

			public void OnActionExecuting(ActionExecutingContext context)
			{
				var req = context.HttpContext.Request;
				_logger.LogInformation($"Uber Request Headers: {JsonConvert.SerializeObject(req.Headers)}");
				if (req.Headers.Any() && req.Headers.Any(x => x.Key == _signatureHeader))
				{
					var incomingBase64Signature = req.Headers.FirstOrDefault(x => x.Key == _signatureHeader).Value.ToString();

					if (incomingBase64Signature != null)
					{
						var isValid = IsValidRequest(req, incomingBase64Signature);
						if (isValid.Result)
						{
							// Authorized
						}
						else
						{
							context.Result = new UnauthorizedResult();
						}
					}
					else
					{
						context.Result = new UnauthorizedResult();
					}
				}
				else
				{
					context.Result = new UnauthorizedResult();
				}
			}
			private async Task<bool> IsValidRequest(HttpRequest req, string incomingBase64Signature)
			{
				try
				{

					req.Body.Seek(0, SeekOrigin.Begin);

					using var reader = new StreamReader(req.Body, Encoding.UTF8);

					var body = await reader.ReadToEndAsync().ConfigureAwait(false);
					body = body.Replace(" ", "").Replace("\r\n", "").Replace("\t", "").Replace("\\", "");
					var secretKeyBytes = Encoding.ASCII.GetBytes(_settings.UberEatsLoginSettings.Secret);
					using var hmac = new HMACSHA256(secretKeyBytes);
					var bodyHash = hmac.ComputeHash(Encoding.ASCII.GetBytes(body));
					var signature = Convert.FromHexString(incomingBase64Signature);

					return bodyHash.SequenceEqual(signature);
				}
				catch(Exception ex)
				{
					_logger.LogError(ex.Message);
					_logger.LogError(incomingBase64Signature);
					return false;
				}
			}
		}
	}
}
