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

		var newOpeningTime = "08:00"; // will be set in config later
		if (string.IsNullOrWhiteSpace(newOpeningTime))
			return new BadRequestObjectResult("Default opening time not found in config.");

		var result = await _repository.Get<StoreHours>();

		if (result.IsFailure)
		{
			_logger.LogError($"Failed to retrieve store hours: {result.Error}");
			return new StatusCodeResult(StatusCodes.Status500InternalServerError);
		}

		var allStoresHours = result.Value;

		foreach (var storeHours in allStoresHours)
		{
			var updated = false;

			foreach (var storeHoursData in storeHours.StoreHoursData)
			{
				var key = storeHoursData.Key;
				var value = storeHoursData.Value;

				var times = value.Split('-');
				if (times.Length == 2)
				{
					var startTime = times[0].Trim();
					var closingTime = times[1].Trim();

					var newValue = $"{newOpeningTime}-{closingTime}";
					if (storeHours.StoreHoursData[key] != newValue)
					{
						storeHours.StoreHoursData[key] = newValue;
						updated = true;
					}
				}
			}

			if (updated)
			{
				await _repository.Update(storeHours);
			}
		}

		return new OkObjectResult("Store opening hours updated successfully.");
	}
}
