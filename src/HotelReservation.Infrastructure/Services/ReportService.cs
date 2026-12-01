using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace HotelReservation.Infrastructure.Services;

public sealed class ReportService : IReportService
{
    public ReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerateReservationPdf(ReservationDetailsDto reservation, byte[] qrCodeBytes)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(11));

                page.Header().Row(row =>
                {
                    row.RelativeItem().Text("HÔTEL - BON DE RÉSERVATION")
                        .FontSize(18)
                        .Bold()
                        .FontColor(Colors.Blue.Darken2);
                    row.ConstantItem(160).AlignRight().Text($"Réf. {reservation.Code}").Bold();
                });

                page.Content().Column(column =>
                {
                    column.Spacing(8);

                    column.Item().PaddingTop(15).Text("BON DE RÉSERVATION")
                        .FontSize(16).Bold().AlignCenter();

                    column.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.ConstantColumn(130);
                            columns.RelativeColumn();
                        });

                        AddRow(table, "Client", reservation.Client.FullName);
                        AddRow(table, "Email", reservation.Client.Email);
                        AddRow(table, "Téléphone", reservation.Client.Phone);
                        AddRow(table, "Chambre", $"{reservation.RoomNumber} - {reservation.RoomTypeName} (étage {reservation.Floor})");
                        AddRow(table, "Arrivée", $"{reservation.CheckIn:dd/MM/yyyy}");
                        AddRow(table, "Départ", $"{reservation.CheckOut:dd/MM/yyyy}");
                        AddRow(table, "Nombre de personnes", reservation.Guests.ToString());
                        AddRow(table, "Statut", reservation.Status.ToString());
                        AddRow(table, "Montant total", $"{reservation.TotalAmount:0.00} MAD");
                    });

                    if (!string.IsNullOrWhiteSpace(reservation.Notes))
                    {
                        column.Item().PaddingTop(10).Text(text =>
                        {
                            text.Span("Notes : ").Bold();
                            text.Span(reservation.Notes);
                        });
                    }

                    column.Item().PaddingTop(25).Row(row =>
                    {
                        row.RelativeItem().Column(left =>
                        {
                            left.Item().Text("Présentez ce bon et le QR Code lors de votre arrivée.").Italic();
                            left.Item().PaddingTop(8).Text($"Émis le {reservation.CreatedAt:dd/MM/yyyy HH:mm}");
                        });
                        row.ConstantItem(110).Height(110).Image(qrCodeBytes).FitArea();
                    });
                });

                page.Footer().AlignCenter().Text("Document généré automatiquement - Hôtel Reservation");
            });
        }).GeneratePdf();
    }

    private static void AddRow(QuestPDF.Fluent.TableDescriptor table, string label, string value)
    {
        table.Cell().Text(label).Bold();
        table.Cell().Text(value);
    }
}
