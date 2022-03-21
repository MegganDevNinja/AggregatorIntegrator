namespace PoS
{
	internal class Endpoint
	{
		internal string ServiceName { get; set; } = string.Empty;
		internal string MethodName { get; set; } = string.Empty;
		internal string UrlSuffix => $"/{ServiceName}REST.svc/json/{MethodName}";
	}
}
