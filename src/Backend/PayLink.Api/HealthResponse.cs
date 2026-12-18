namespace PayLink.Api;

public sealed record HealthResponse(string Status, string Service)
{
    public static HealthResponse Create() => new("Healthy", "PayLink API");
}
