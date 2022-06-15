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
				if (req.Headers.Any() && req.Headers.Any(x => x.Key == _signatureHeader))
				{
					var incomingBase64Signature = req.Headers.FirstOrDefault(x => x.Key == _signatureHeader).Value.ToString();

					if (incomingBase64Signature != null)
					{
						_logger.LogWarning(incomingBase64Signature);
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
				var requestContentBase64String = "";

				var hash = await ComputeHash(req).ConfigureAwait(false);
				if (hash != Array.Empty<byte>())
				{
					requestContentBase64String = Convert.ToBase64String(hash);
				}
				var data = string.Format(requestContentBase64String);
				var secretKeyBytes = Encoding.ASCII.GetBytes(_settings.UberClientSecret);
				var signature = Encoding.UTF8.GetBytes(data);

				using var hmac = new HMACSHA256(secretKeyBytes);
				var signatureBytes = hmac.ComputeHash(signature);
				return (incomingBase64Signature.Equals(Convert.ToBase64String(signatureBytes), StringComparison.Ordinal));
			}

			private async Task<byte[]> ComputeHash(HttpRequest request)
			{
				using var md5 = MD5.Create();
				byte[] hash = Array.Empty<byte>();
				var content = await GetBodyBytesAsync(request).ConfigureAwait(false);
				if (content.Length != 0)
				{
					hash = md5.ComputeHash(content);
				}
				return hash;
			}

			private async Task<byte[]> GetBodyBytesAsync(HttpRequest req)
			{
				req.Body.Seek(0, SeekOrigin.Begin);

				using var reader = new StreamReader(req.Body);

				var body = await reader.ReadToEndAsync().ConfigureAwait(false);
				_logger.LogWarning(body);
				return Encoding.ASCII.GetBytes(body);
			}
		}
	}
}
