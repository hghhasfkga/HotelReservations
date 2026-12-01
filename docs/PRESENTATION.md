# Plan de présentation — Hotel Reservation

Ce fichier décrit les slides générés dans `Presentation.pptx`.
Pour régénérer le fichier (aucun PowerPoint requis) :

```powershell
powershell -ExecutionPolicy Bypass -File docs/generate-presentation.ps1
```

## Slide 1 — Titre

**Hotel Reservation**  
Application hôtelière .NET complète — WPF MVVM + ASP.NET Core MVC + EF Core

## Slide 2 — Contexte et objectifs

- Informatiser les réservations d'un hôtel.
- Deux publics : personnel (back-office Windows) et clients (web).
- Centraliser la logique métier dans une couche réutilisable.
- Produire PDF, QR Code, e-mails, logs, import/export.

## Slide 3 — Architecture globale

- Domain : entités et énumérations.
- Application : DTOs, services, interfaces, règles de requête.
- Infrastructure : EF Core, Identity, PDF, QR, SMTP, Excel/CSV, Serilog.
- Web : ASP.NET Core MVC (front-office).
- Desktop : WPF MVVM (back-office).

## Slide 4 — Modèle de données

- Client, Employee, ApplicationUser.
- RoomType, RoomImage, SeasonalRate, Room.
- Reservation, Payment, Alert.
- Relations et contraintes configurées en Fluent API.

## Slide 5 — Back-office WPF

- Connexion avec rôles.
- Tableau de bord : réservations, revenus, alertes.
- CRUD clients, employés, chambres, tarifs, images.
- Suivi des réservations et paiements.
- Navigation MVVM avec CommunityToolkit.

## Slide 6 — Front-office MVC

- Inscription et connexion client.
- Recherche de chambres disponibles.
- Réservation avec calcul du prix et contrôle des chevauchements.
- Consultation, annulation, PDF et QR Code.

## Slide 7 — Services transversaux

- QuestPDF : bon de réservation.
- QRCoder : QR Code de check-in.
- MailKit : confirmation asynchrone avec PDF joint.
- ClosedXML / CSV : import et export.
- Serilog : logs quotidiens.

## Slide 8 — Authentification et sécurité

- ASP.NET Core Identity avec clés `int`.
- Rôles : Admin, Manager, Receptionist, Client.
- Cookies d'authentification.
- Token antiforgery sur les formulaires.
- Accès aux réservations filtré par utilisateur ou rôle.

## Slide 9 — Installation

```powershell
dotnet restore HotelReservation.slnx
dotnet build HotelReservation.slnx
dotnet run --project src/HotelReservation.Web/HotelReservation.Web.csproj
dotnet run --project src/HotelReservation.Desktop/HotelReservation.Desktop.csproj
```

Base : `Server=.\SQLEXPRESS;Database=HotelReservation;...`

## Slide 10 — Tests et résultats

- Build : 0 erreur, 0 avertissement.
- Pages publiques : HTTP 200.
- Route privée : redirection vers login.
- Connexion + création de réservation : OK.
- PDF : HTTP 200 `application/pdf`.
- QR : HTTP 200 `image/png`.
- Seed SQL Server Express : OK.

## Slide 11 — Limites et améliorations

- Migrations EF Core à ajouter pour la production.
- Tests automatisés à étendre.
- Visibilité des écrans selon les rôles.
- Vraies photos de chambres et SMTP réel.
- Graphiques de revenus dans le tableau de bord.

## Slide 12 — Conclusion

- Application complète et fonctionnelle.
- Architecture propre et réutilisable.
- Cycle réservation → confirmation → PDF/QR validé.
- Prête pour évolution et mise en production.
