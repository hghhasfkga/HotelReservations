# Plan de presentation - Hotel Reservation

Ce fichier decrit les slides du livrable `Presentation.pptx`.
Pour regenerer le PPTX (aucun PowerPoint requis) :

```powershell
powershell -ExecutionPolicy Bypass -File docs/generate-presentation.ps1
```

## Slide 1 - Titre
**Hotel Reservation**  
Application hoteliere .NET complete - WPF MVVM + ASP.NET Core MVC + EF Core

## Slide 2 - Contexte et objectifs
- Informatiser les reservations d'un hotel.
- Deux publics : personnel (back-office Windows) et clients (web).
- Centraliser la logique metier dans une couche reutilisable.
- Produire PDF, QR Code, e-mails, logs, import/export.

## Slide 3 - Architecture globale
- Domain : entites et enumerations.
- Application : DTOs, services, interfaces, regles de requete.
- Infrastructure : EF Core, Identity, PDF, QR, SMTP, Excel/CSV, Serilog.
- Web : ASP.NET Core MVC (front-office).
- Desktop : WPF MVVM (back-office).

## Slide 4 - Modele de donnees
- Client, Employee, ApplicationUser.
- RoomType, RoomImage, SeasonalRate, Room.
- Reservation, Payment, Alert.
- Relations et contraintes configurees en Fluent API.

## Slide 5 - Back-office WPF
- Connexion avec roles.
- Tableau de bord : reservations, revenus, alertes.
- CRUD clients/chambres/tarifs/employes/reservations/paiements.
- Gestion des comptes du personnel : creation, roles, activation/desactivation.
- Recherche, filtrage, tri, pagination.
- Export/import Excel/CSV.

## Slide 6 - Front-office Web
- Inscription/connexion client.
- Consultation des chambres et disponibilites.
- Reservation avec controle de disponibilite.
- Consultation/annulation des reservations.
- Interface moderne HTML/CSS/JS vanilla (sans framework).

## Slide 7 - Services techniques
- EF Core + SQL Server Express.
- Identity + roles.
- QuestPDF (bon PDF).
- QRCoder (QR Code).
- MailKit (SMTP local de capture).
- Serilog (logs).

## Slide 8 - Securite
- Hash des mots de passe.
- Separation client / personnel.
- Validation serveur.
- Secrets SMTP hors du code (variables d'environnement).

## Slide 9 - Demonstration
- Lancer SMTP local + Web + Desktop.
- Creer une reservation client.
- Verifier PDF, QR Code et e-mail `.eml`.
- Gerer la reservation depuis le back-office.

## Slide 10 - Conclusion
- Objectifs du cahier des charges couverts.
- Architecture propre et evolutive.
- Pistes : migrations EF Core, tests automatises, deploiement.
