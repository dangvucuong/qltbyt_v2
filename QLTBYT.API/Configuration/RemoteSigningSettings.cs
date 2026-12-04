namespace QLTBYT.API.Configuration;

public sealed class RemoteSigningSettings
{
    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string SpId { get; set; } = "";
    public string SpPassword { get; set; } = "";
    public string TsaUrl { get; set; } = "";
}
