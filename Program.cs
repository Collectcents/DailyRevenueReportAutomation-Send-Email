using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace RevenueReportEmailer;

internal static class Program
{
    private static StreamWriter? _logWriter;
    private static string _logPath = "";

    private static int Main(string[] args)
    {
        try
        {
            // ── Set up log file in the app's directory ────────────────
            var logDir = AppContext.BaseDirectory;
            var logFileName = $"ErrorLogs.log";
            _logPath = Path.Combine(logDir, logFileName);
            _logWriter = new StreamWriter(_logPath, append: true) { AutoFlush = true };

            Log("=== Revenue Report Emailer Started ===");
            Log($"Log file: {_logPath}");

            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddEnvironmentVariables()
                .Build();

            // ── SMTP settings ─────────────────────────────────────────
            var smtpHost = config["Smtp:Host"]
                ?? throw new InvalidOperationException("Smtp:Host is not configured.");
            var smtpPort = int.Parse(config["Smtp:Port"] ?? "587");
            var smtpUser = config["Smtp:Username"]
                ?? throw new InvalidOperationException("Smtp:Username is not configured.");
            var smtpPass = config["Smtp:Password"]
                ?? throw new InvalidOperationException("Smtp:Password is not configured.");
            var useSsl = bool.Parse(config["Smtp:UseSsl"] ?? "true");

            Log($"SMTP: {smtpHost}:{smtpPort} (SSL: {useSsl})");
            Log($"SMTP User: {smtpUser}");

            // ── Email settings ────────────────────────────────────────
            var from = config["Email:From"]
                ?? throw new InvalidOperationException("Email:From is not configured.");
            var toRaw = config["Email:To"]
                ?? throw new InvalidOperationException("Email:To is not configured.");
            var ccRaw = config["Email:Cc"] ?? "";
            var subject = config["Email:Subject"] ?? "Revenue Report";
            var body = config["Email:Body"] ?? "<p>Please find attached the Revenue Report.</p>";

            Log($"From: {from}");
            Log($"To: {toRaw}");
            if (!string.IsNullOrWhiteSpace(ccRaw))
                Log($"CC: {ccRaw}");
            Log($"Subject: {subject}");

            // ── Report file ───────────────────────────────────────────
            var filePath = config["Report:FilePath"]
                ?? throw new InvalidOperationException("Report:FilePath is not configured.");

            if (!File.Exists(filePath))
                throw new FileNotFoundException($"Report file not found: {filePath}");

            var fileSize = new FileInfo(filePath).Length;
            Log($"Report: {filePath} ({fileSize / 1024.0:F1} KB)");

            // ── Build the email ───────────────────────────────────────
            using var message = new MailMessage();
            message.From = new MailAddress(from);
            message.Subject = subject;
            message.Body = body;
            message.IsBodyHtml = true;

            foreach (var to in toRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                message.To.Add(to);

            if (!string.IsNullOrWhiteSpace(ccRaw))
            {
                foreach (var cc in ccRaw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    message.CC.Add(cc);
            }

            var attachment = new Attachment(filePath);
            message.Attachments.Add(attachment);
            Log($"Attached: {Path.GetFileName(filePath)}");

            // ── Send ──────────────────────────────────────────────────
            using var smtp = new SmtpClient(smtpHost, smtpPort);
            smtp.Credentials = new NetworkCredential(smtpUser, smtpPass);
            smtp.EnableSsl = useSsl;
            smtp.Timeout = 60000;

            Log("Sending email...");
            smtp.Send(message);
            Log("Email sent successfully.");
            Log("=== Completed ===");
            return 0;
        }
        catch (Exception ex)
        {
            Log($"ERROR: {ex.Message}");
            Log($"Stack Trace: {ex.StackTrace}");
            if (ex.InnerException != null)
                Log($"Inner Exception: {ex.InnerException.Message}");
            Console.Error.WriteLine($"ERROR: {ex.Message}");
            return 1;
        }
        finally
        {
            _logWriter?.Dispose();
        }
    }

    private static void Log(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}";
        Console.WriteLine(line);
        _logWriter?.WriteLine(line);
    }
}