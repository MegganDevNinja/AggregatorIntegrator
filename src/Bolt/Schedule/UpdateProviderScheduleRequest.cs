namespace Bolt.Schedule
{
    internal class UpdateProviderScheduleRequest
    {
        public string provider_id { get; set; }
        public ProviderSchedule schedule { get; set; }
    }
}
