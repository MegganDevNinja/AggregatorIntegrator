using System;
using System.Collections.Generic;
using System.Linq;
using AngleSharp;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Graph;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API
{
	public class FilterSwaggerEndpoints : IDocumentFilter
	{
		private readonly List<string> _endpoints;
		private readonly string _env;

		public FilterSwaggerEndpoints(IWebHostEnvironment env)
		{
			_env = env.EnvironmentName;
			_endpoints = new List<string> { "Kiosk" };
		}

		public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
		{
			var hiddenPaths = swaggerDoc.Paths
				.Where(pathItem => !FindAllowedPath(pathItem.Key, context))
				.ToList();

			var hiddenSchemas = swaggerDoc.Components.Schemas
				.Where(schema => !FindAllowedSchema(schema.Key))
			    .ToList();

			if (_env == "Production")
			{
				foreach (var path in hiddenPaths)
				{
					swaggerDoc.Paths.Remove(path.Key);
				}
				foreach (var schema in hiddenSchemas)
				{
					swaggerDoc.Components.Schemas.Remove(schema.Key);
				}
			}
		}

		private bool FindAllowedPath(string path, DocumentFilterContext context)
		{
			return path.StartsWith("/Kiosk", StringComparison.OrdinalIgnoreCase);
		}

		private bool FindAllowedSchema(string schemaName)
		{
			return schemaName.Contains("Kiosk", StringComparison.OrdinalIgnoreCase);
		}
	}
}

