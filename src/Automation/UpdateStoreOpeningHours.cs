using System;
using System.Linq;
using System.Threading.Tasks;
using Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Persistence;
using Persistence.Entities;

namespace Automation;

public class UpdateStoreOpeningHours
{
	private readonly ILogger<UpdateStoreOpeningHours> _logger;
	private readonly Repository _repository;
	private readonly Settings _settings;

	public UpdateStoreOpeningHours(
		ILogger<UpdateStoreOpeningHours> logger,
		Repository repository, IOptions<Settings> settings)
	{
		_logger = logger;
		_repository = repository;
		_settings = settings.Value;
	}

	[Function("UpdateStoreOpeningHours")]
	public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
	{
		_logger.LogInformation("Processing update for all store opening hours.");

		var newOpeningTime = "07:00";
		if (string.IsNullOrWhiteSpace(newOpeningTime))
			return new BadRequestObjectResult("Default opening time not found in config.");

		var allStoresHours = await _repository.Get<StoreHours>();
		if (allStoresHours.IsFailure)
		{
			_logger.LogError($"Failed to retrieve store hours: {allStoresHours.Error}");
			return new StatusCodeResult(StatusCodes.Status500InternalServerError);
		}

		foreach (var store in allStoresHours.Value)
		{
			if (store?.StoreHoursData == null || store.StoreHoursData.Count == 0)
				continue;

			var updated = false;

			foreach (var time in store.StoreHoursData)
			{
				var day = time.Key;
				var value = time.Value;

				if (string.IsNullOrWhiteSpace(value))
					continue;

				var tradingHours = value.Split('-', 2, StringSplitOptions.TrimEntries);
				if (tradingHours.Length != 2)
					continue;

				var opening = tradingHours[0];
				var closing = tradingHours[1];

				var newValue = $"{newOpeningTime}-{closing}";
				if (string.Equals(value, newValue, StringComparison.Ordinal))
					continue;

				//store.StoreHoursData[day] = newValue;

				//var prop = typeof(StoreHours).GetProperty(day,
				//	System.Reflection.BindingFlags.Public |
				//	System.Reflection.BindingFlags.Instance |
				//	System.Reflection.BindingFlags.IgnoreCase);

				//prop?.SetValue(store, newValue);
				//updated = true;
				if (store.BkId == null) 
				continue;

				await _repository.UpdateStoreOpeningHoursAsync(store.BkId, day, newValue); 
				
			}
		}


		return new OkObjectResult("Store opening hours updated successfully.");
	}

}
