using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Persistence;
using Persistence.Entities;

namespace Automation;

public class UpdateStoreOpeningHours
{
	private readonly ILogger<UpdateStoreOpeningHours> _logger;
	private readonly Repository _repository;

	public UpdateStoreOpeningHours(
		ILogger<UpdateStoreOpeningHours> logger,
		Repository repository)
	{
		_logger = logger;
		_repository = repository;
	}

	[Function("UpdateStoreOpeningHours")]
	public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
	{
		_logger.LogInformation("Processing update for all store opening hours.");

		var newOpeningTime = "08:00";
		if (string.IsNullOrWhiteSpace(newOpeningTime))
			return new BadRequestObjectResult("Default opening time not found in config.");

		var allStoresHours = await _repository.Get<StoreHours>();
		if (allStoresHours.IsFailure)
		{
			_logger.LogError($"Failed to retrieve store hours: {allStoresHours.Error}");
			return new StatusCodeResult(StatusCodes.Status500InternalServerError);
		}

		foreach (var storeHours in allStoresHours.Value)
		{
			if (storeHours?.StoreHoursData == null || storeHours.StoreHoursData.Count == 0)
				continue;

			var updated = false;

			foreach (var key in storeHours.StoreHoursData.Keys.ToArray())
			{
				var value = storeHours.StoreHoursData[key];

				if (string.IsNullOrWhiteSpace(value))
				{
					continue;
				}

				var parts = value.Split('-', 2, StringSplitOptions.TrimEntries);
				if (parts.Length != 2)
					continue;
				
				var openingTime = parts[0];
				var closingTime = parts[1];

				if (openingTime.StartsWith("00"))
					continue;

				var newValue = $"{newOpeningTime}-{closingTime}";

				if (!string.Equals(value, newValue, StringComparison.Ordinal))
				{
					storeHours.StoreHoursData[key] = newValue;
					SetDay(storeHours, key, newValue);
					updated = true;
				}
			}

			if (updated)
				await _repository.Update(storeHours);
		}

		return new OkObjectResult("Store opening hours updated successfully.");
	}

	private static void SetDay(StoreHours e, string day, string value)
	{
		switch (day)
		{
			case "Monday": e.Monday = value; break;
			case "Tuesday": e.Tuesday = value; break;
			case "Wednesday": e.Wednesday = value; break;
			case "Thursday": e.Thursday = value; break;
			case "Friday": e.Friday = value; break;
			case "Saturday": e.Saturday = value; break;
			case "Sunday": e.Sunday = value; break;
			default:
				var d = day.Trim().ToLowerInvariant();
				if (d == "monday") e.Monday = value;
				else if (d == "tuesday") e.Tuesday = value;
				else if (d == "wednesday") e.Wednesday = value;
				else if (d == "thursday") e.Thursday = value;
				else if (d == "friday") e.Friday = value;
				else if (d == "saturday") e.Saturday = value;
				else if (d == "sunday") e.Sunday = value;
				break;
		}
	}

}
