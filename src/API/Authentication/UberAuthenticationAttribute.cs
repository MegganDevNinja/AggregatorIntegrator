using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace API.Authentication
{
	[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
	public class UberAuthenticationAttribute : Attribute, IAsyncActionFilter
	{
		private readonly string _signatureHeader = "X-Uber-Signature";

		public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
		{
			var req = context.HttpContext.Request;
			if (req.Headers.Any() && req.Headers.Any(x => x.Key == _signatureHeader))
			{

			}
			else
			{
				context.Result = new UnauthorizedResult();
			}

			if (context.Result == null)
			{
				await next().ConfigureAwait(false);
			}
		}
	}
}
