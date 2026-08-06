using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Renci.SshNet;
using SSHTerminal.Models;

namespace SSHTerminal.Services;

public class SshService : IDisposable
{
    private SshClient? _client;
    private ShellStream? _shellStream;
    private SftpClient? _sftpClient;
    private CancellationTokenSource? _cts;

    public bool IsConnected => _client?.IsConnected == true;
    public event Action<string>? OutputReceived;
    public event Action? Disconnected;
    public event Action<string>? ErrorOccurred;

    public async Task ConnectAsync(SshConnectionProfile profile, CancellationToken ct = default)
    {
        try
        {
            Disconnect();
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            var auth = new List<AuthenticationMethod>();
            if (profile.AuthMethod == AuthMethod.Password || profile.AuthMethod == AuthMethod.Both)
            {
                if (!string.IsNullOrEmpty(profile.Password))
                    auth.Add(new PasswordAuthenticationMethod(profile.Username, profile.Password));
            }
            if (profile.AuthMethod == AuthMethod.KeyFile || profile.AuthMethod == AuthMethod.Both)
            {
                if (!string.IsNullOrEmpty(profile.PrivateKeyPath) && File.Exists(profile.PrivateKeyPath))
                {
                    var keyFile = new PrivateKeyFile(profile.PrivateKeyPath, profile.Passphrase);
                    auth.Add(new PrivateKeyAuthenticationMethod(profile.Username, keyFile));
                }
            }

            if (auth.Count == 0)
            {
                auth.Add(new PasswordAuthenticationMethod(profile.Username, profile.Password));
            }

            var connInfo = new ConnectionInfo(profile.Host, profile.Port, profile.Username, auth.ToArray())
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            _client = new SshClient(connInfo);
            _client.ConnectionInfo.Timeout = TimeSpan.FromSeconds(30);

            await Task.Run(() => _client.Connect(), ct);

            _shellStream = _client.CreateShellStream(
                "xterm-256color",
                (uint)120, (uint)40,
                800, 600,
                1024);

            _sftpClient = new SftpClient(connInfo);
            _sftpClient.Connect();

            profile.ConnectCount++;
            profile.LastConnected = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            _ = ReadOutputAsync(_cts.Token);
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Connection failed: {ex.Message}");
            throw;
        }
    }

    private async Task ReadOutputAsync(CancellationToken ct)
    {
        try
        {
            var buffer = new byte[4096];
            while (!ct.IsCancellationRequested && _shellStream != null && _shellStream.DataAvailable)
            {
                var read = await _shellStream.ReadAsync(buffer, 0, buffer.Length, ct);
                if (read > 0)
                {
                    var text = System.Text.Encoding.UTF8.GetString(buffer, 0, read);
                    OutputReceived?.Invoke(text);
                }
                await Task.Delay(10, ct);
            }

            while (!ct.IsCancellationRequested && _client?.IsConnected == true)
            {
                if (_shellStream != null && _shellStream.DataAvailable)
                {
                    var read = await _shellStream.ReadAsync(buffer, 0, buffer.Length, ct);
                    if (read > 0)
                    {
                        var text = System.Text.Encoding.UTF8.GetString(buffer, 0, read);
                        OutputReceived?.Invoke(text);
                    }
                }
                else
                {
                    await Task.Delay(50, ct);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke($"Read error: {ex.Message}");
        }
        finally
        {
            Disconnected?.Invoke();
        }
    }

    public void SendCommand(string command)
    {
        if (_shellStream != null && _shellStream.CanWrite)
        {
            _shellStream.WriteLine(command);
        }
    }

    public void SendBytes(byte[] data)
    {
        if (_shellStream != null && _shellStream.CanWrite)
        {
            _shellStream.Write(data, 0, data.Length);
        }
    }

    public void SendKey(string key)
    {
        if (_shellStream == null || !_shellStream.CanWrite) return;

        var bytes = key switch
        {
            "Enter" => new byte[] { 0x0D },
            "Tab" => new byte[] { 0x09 },
            "Backspace" => new byte[] { 0x7F },
            "Delete" => new byte[] { 0x1B, 0x5B, 0x33, 0x7E },
            "Up" => new byte[] { 0x1B, 0x5B, 0x41 },
            "Down" => new byte[] { 0x1B, 0x5B, 0x42 },
            "Right" => new byte[] { 0x1B, 0x5B, 0x43 },
            "Left" => new byte[] { 0x1B, 0x5B, 0x44 },
            "Home" => new byte[] { 0x1B, 0x5B, 0x48 },
            "End" => new byte[] { 0x1B, 0x5B, 0x46 },
            "PageUp" => new byte[] { 0x1B, 0x5B, 0x35, 0x7E },
            "PageDown" => new byte[] { 0x1B, 0x5B, 0x36, 0x7E },
            "Ctrl+C" => new byte[] { 0x03 },
            "Ctrl+Z" => new byte[] { 0x1A },
            "Ctrl+D" => new byte[] { 0x04 },
            "Ctrl+L" => new byte[] { 0x0C },
            "Ctrl+U" => new byte[] { 0x15 },
            "Ctrl+A" => new byte[] { 0x01 },
            "Ctrl+E" => new byte[] { 0x05 },
            _ => System.Text.Encoding.UTF8.GetBytes(key)
        };

        _shellStream.Write(bytes, 0, bytes.Length);
    }

    public string[] ListDirectory(string path = ".")
    {
        if (_sftpClient == null || !_sftpClient.IsConnected)
            return Array.Empty<string>();

        var entries = _sftpClient.ListDirectory(path);
        var result = new List<string>();
        foreach (var entry in entries)
        {
            var prefix = entry.IsDirectory ? "d" : "-";
            var size = entry.Length.ToString().PadLeft(12);
            var date = entry.LastWriteTime.ToString("MMM dd HH:mm");
            result.Add($"{prefix} {size} {date} {entry.Name}");
        }
        return result.ToArray();
    }

    public byte[] DownloadFile(string remotePath)
    {
        if (_sftpClient == null || !_sftpClient.IsConnected)
            throw new InvalidOperationException("SFTP not connected");

        using var ms = new MemoryStream();
        _sftpClient.DownloadFile(remotePath, ms);
        return ms.ToArray();
    }

    public void UploadFile(string remotePath, byte[] data)
    {
        if (_sftpClient == null || !_sftpClient.IsConnected)
            throw new InvalidOperationException("SFTP not connected");

        using var ms = new MemoryStream(data);
        _sftpClient.UploadFile(ms, remotePath);
    }

    public string GetWorkingDirectory()
    {
        if (_client == null || !_client.IsConnected) return "/";
        using var cmd = _client.RunCommand("pwd");
        return cmd.Result.Trim();
    }

    public void Disconnect()
    {
        _cts?.Cancel();
        _shellStream?.Close();
        _shellStream?.Dispose();
        _sftpClient?.Disconnect();
        _sftpClient?.Dispose();
        _client?.Disconnect();
        _client?.Dispose();
        _shellStream = null;
        _sftpClient = null;
        _client = null;
        _cts = null;
    }

    public void Dispose()
    {
        Disconnect();
        GC.SuppressFinalize(this);
    }
}
