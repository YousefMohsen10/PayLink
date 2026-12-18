namespace PayLink.Modules.BillerIntegration.Infrastructure.Adapters;

public sealed class BillerAdapterOptions
{
    public const string SectionName = "BillerIntegration:Adapters";
    public string ElectroCoBaseUrl { get; set; } = "http://localhost:5101";
    public string ElectroCoVersion { get; set; } = "v1";
    public string ElectroCoV2SigningSecret { get; set; } = "development-electroco-v2-secret-change-me";
    public string AquaCoBaseUrl { get; set; } = "http://localhost:5102";
    public string TopUpNetBaseUrl { get; set; } = "http://localhost:5103";
    public int TimeoutSeconds { get; set; } = 10;
}
