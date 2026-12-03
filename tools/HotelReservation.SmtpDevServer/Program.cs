using System.Net;
using System.Net.Sockets;
using System.Text;

var outputDirectory = args.Length > 0
    ? args[0]
    : Path.Combine(Directory.GetCurrentDirectory(), "logs", "emails");
var port = args.Length > 1 && int.TryParse(args[1], out var parsedPort) ? parsedPort : 2525;

Directory.CreateDirectory(outputDirectory);

var listener = new TcpListener(IPAddress.Loopback, port);
listener.Start();

Console.WriteLine($"SMTP capture server listening on 127.0.0.1:{port}");
Console.WriteLine($"Messages will be saved to: {Path.GetFullPath(outputDirectory)}");
Console.WriteLine("Press Ctrl+C to stop.");

while (true)
{
    var client = await listener.AcceptTcpClientAsync();
    _ = Task.Run(() => HandleClientAsync(client, outputDirectory));
}

static async Task HandleClientAsync(TcpClient client, string outputDirectory)
{
    using (client)
    {
        client.NoDelay = true;
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, leaveOpen: true);
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), 1024, leaveOpen: true)
        {
            NewLine = "\r\n",
            AutoFlush = true
        };

        await writer.WriteLineAsync("220 HotelReservation SMTP capture ready");

        string? from = null;
        var recipients = new List<string>();

        while (true)
        {
            var line = await reader.ReadLineAsync();
            if (line is null)
            {
                break;
            }

            var command = line.ToUpperInvariant();

            if (command.StartsWith("EHLO") || command.StartsWith("HELO"))
            {
                await writer.WriteLineAsync("250-localhost");
                await writer.WriteLineAsync("250 HELP");
            }
            else if (command.StartsWith("MAIL FROM:"))
            {
                from = line[10..].Trim();
                await writer.WriteLineAsync("250 OK");
            }
            else if (command.StartsWith("RCPT TO:"))
            {
                recipients.Add(line[8..].Trim());
                await writer.WriteLineAsync("250 OK");
            }
            else if (command == "DATA")
            {
                await writer.WriteLineAsync("354 End data with <CR><LF>.<CR><LF>");
                var message = await ReadDataAsync(reader);

                var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                var recipientPart = recipients.Count == 0
                    ? "unknown"
                    : string.Join("_", recipients)
                        .Replace("<", string.Empty)
                        .Replace(">", string.Empty)
                        .Replace("@", "_at_")
                        .Replace("/", "_")
                        .Replace("\\", "_");
                var fileName = $"{stamp}-{recipientPart}.eml";
                var filePath = Path.Combine(outputDirectory, fileName);

                var envelope = $"X-Capture-From: {from}{Environment.NewLine}X-Capture-To: {string.Join(", ", recipients)}{Environment.NewLine}";
                await File.WriteAllTextAsync(filePath, envelope + message, Encoding.UTF8);

                await writer.WriteLineAsync("250 OK: message queued");
                Console.WriteLine($"Captured: {filePath}");
                from = null;
                recipients.Clear();
            }
            else if (command.StartsWith("RSET"))
            {
                from = null;
                recipients.Clear();
                await writer.WriteLineAsync("250 OK");
            }
            else if (command.StartsWith("NOOP"))
            {
                await writer.WriteLineAsync("250 OK");
            }
            else if (command.StartsWith("QUIT"))
            {
                await writer.WriteLineAsync("221 Bye");
                break;
            }
            else
            {
                await writer.WriteLineAsync("500 Command not recognized");
            }
        }
    }
}

static async Task<string> ReadDataAsync(StreamReader reader)
{
    var builder = new StringBuilder();

    while (true)
    {
        var line = await reader.ReadLineAsync();
        if (line is null || line == ".")
        {
            break;
        }

        if (line.StartsWith("..", StringComparison.Ordinal))
        {
            line = line[1..];
        }

        builder.Append(line).Append('\n');
    }

    return builder.ToString();
}
