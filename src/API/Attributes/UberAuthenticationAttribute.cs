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
using static System.Net.Mime.MediaTypeNames;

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
				_logger.LogInformation($"Uber Request Body: {JsonConvert.SerializeObject(req.Body)}");
				if (req.Headers.Any() && req.Headers.Any(x => x.Key == _signatureHeader))
				{
					var incomingBase64Signature = req.Headers.FirstOrDefault(x => x.Key == _signatureHeader).Value.ToString();
					_logger.LogInformation($"Uber Request Base 64 Signature: {incomingBase64Signature}");
					if (incomingBase64Signature != null)
					{
						var isValid = IsValidRequest(req, incomingBase64Signature);
						if (isValid.Result)
						{
							// Authorized
						}
						else
						{
							_logger.LogInformation($"Uber Request IsValidRequest Result UnAuth");
							context.Result = new UnauthorizedResult();
						}
					}
					else
					{
						_logger.LogInformation($"Uber Request IsValidRequest Result incomingBase64Signature is null ");
						context.Result = new UnauthorizedResult();
					}
				}
				else
				{
					_logger.LogInformation($"Uber Request IsValidRequest Result Header does not contain Signature ");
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
					_logger.LogInformation($"Uber Request Body IsValidMethod: {body}");
					var secretKeyBytes = Encoding.ASCII.GetBytes(_settings.UberEatsLoginSettings.Secret);
					_logger.LogInformation($"Uber Request Secret Vlaue: {_settings.UberEatsLoginSettings.Secret}");
					using var hmac = new HMACSHA256(secretKeyBytes);
					var bodyHash = hmac.ComputeHash(Encoding.ASCII.GetBytes(body));
					var signature = Convert.FromHexString(incomingBase64Signature);

					var test = bodyHash.SequenceEqual(signature);
					_logger.LogInformation($"Uber Request IsValidRequest Result: {test}");
					return test;
				}
				catch(Exception ex)
				{
					_logger.LogInformation($"Threw Exception {ex}");
					_logger.LogError(ex.Message);
					_logger.LogError(incomingBase64Signature);
					return false;
				}
			}
		}
	}
}
