namespace Bolt.Schedule
{
    internal class UpdateProviderScheduleRequest
    {
        public string provider_id { get; set; } = default!;
		public ProviderSchedule schedule { get; set; } = default!;
	}
}
