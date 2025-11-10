using Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace API.Attributes
{
    public class ApiKeyAttribute : TypeFilterAttribute
    {
        public ApiKeyAttribute() : base(typeof(ApiKeyFilter))
        {

        }

        private class ApiKeyFilter : IActionFilter
        {
            private readonly Settings _settings;

            public ApiKeyFilter(IOptions<Settings> options)
            {
                _settings = options.Value;
            }

            public void OnActionExecuted(ActionExecutedContext context)
            {
            }

            public void OnActionExecuting(ActionExecutingContext context)
            {
                if (!context.HttpContext.Request.Headers.TryGetValue(Common.Constants.ApiKey, out var extractedApiKey))
                {
                    context.Result = new ContentResult()
                    {
                        StatusCode = 401,
                        Content = "Api Key was not provided"
                    };
                    return;
                }

                if (!_settings.ApiKeys.Exists(item => item.Equals(extractedApiKey)))
                {
                    context.Result = new ContentResult()
                    {
                        StatusCode = 401,
                        Content = "Api Key is not valid"
                    };
                    return;
                }
            }
        }
    }
}
