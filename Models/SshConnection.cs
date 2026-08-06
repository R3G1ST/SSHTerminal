using System.Text.Json.Serialization;

namespace SSHTerminal.Models;

public class SshConnectionProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "New Connection";
    public string Host { get; set; } = "";
    public int Port { get; set; } = 22;
    public string Username { get; set; } = "";
    public AuthMethod AuthMethod { get; set; } = AuthMethod.Password;
    public string Password { get; set; } = "";
    public string PrivateKeyPath { get; set; } = "";
    public string Passphrase { get; set; } = "";
    public string Group { get; set; } = "Default";
    public string LastConnected { get; set; } = "";
    public int ConnectCount { get; set; } = 0;

    [JsonIgnore]
    public string DisplayName => $"{Name} ({Username}@{Host}:{Port})";
}

public enum AuthMethod
{
    Password,
    KeyFile,
    Both
}
