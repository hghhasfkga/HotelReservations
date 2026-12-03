using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Infrastructure.Settings;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace HotelReservation.Infrastructure.Services;

public sealed class EmailService : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> settings, ILogger<EmailService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendReservationConfirmationAsync(
        string toEmail,
        string fullName,
        ReservationDetailsDto reservation,
        byte[] pdfBytes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.SmtpHost))
        {
            _logger.LogWarning("SMTP non configuré : l'email de confirmation n'a pas été envoyé.");
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
        message.To.Add(new MailboxAddress(fullName, toEmail));
        message.Subject = $"Confirmation de réservation {reservation.Code}";

        var body = new TextPart("html")
        {
            Text = $@"
                <h2>Bonjour {System.Net.WebUtility.HtmlEncode(fullName)},</h2>
                <p>Votre réservation <strong>{System.Net.WebUtility.HtmlEncode(reservation.Code)}</strong> a bien été enregistrée.</p>
                <ul>
                    <li>Chambre : {System.Net.WebUtility.HtmlEncode(reservation.RoomNumber)} ({System.Net.WebUtility.HtmlEncode(reservation.RoomTypeName)})</li>
                    <li>Arrivée : {reservation.CheckIn:dd/MM/yyyy}</li>
                    <li>Départ : {reservation.CheckOut:dd/MM/yyyy}</li>
                    <li>Montant : {reservation.TotalAmount:0.00} MAD</li>
                </ul>
                <p>Votre bon de réservation avec QR Code est joint à cet email.</p>
                <p>Cordialement,<br/>L'équipe de l'hôtel</p>"
        };

        var attachment = new MimePart("application", "pdf")
        {
            Content = new MimeContent(new MemoryStream(pdfBytes)),
            ContentDisposition = new ContentDisposition(ContentDisposition.Attachment),
            ContentTransferEncoding = ContentEncoding.Base64,
            FileName = $"BonReservation-{reservation.Code}.pdf"
        };

        message.Body = new Multipart("mixed") { body, attachment };

        try
        {
            using var client = new SmtpClient();
            var options = !_settings.EnableSsl
                ? SecureSocketOptions.StartTlsWhenAvailable
                : _settings.SmtpPort == 465
                    ? SecureSocketOptions.SslOnConnect
                    : SecureSocketOptions.StartTls;

            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, options, cancellationToken);

            if (!string.IsNullOrWhiteSpace(_settings.User))
            {
                await client.AuthenticateAsync(_settings.User, _settings.Password ?? string.Empty, cancellationToken);
            }

            await client.SendAsync(FormatOptions.Default, new SendRequest(message), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email de confirmation envoyé à {Email} pour {Code}", toEmail, reservation.Code);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Echec de l'envoi de l'email de confirmation à {Email} pour {Code}",
                toEmail,
                reservation.Code);
        }
    }
}
