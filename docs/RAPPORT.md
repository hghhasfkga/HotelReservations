# Rapport de projet - Hotel Reservation

## 1. Contexte

Une chaine hoteliere souhaite informatiser la gestion de ses reservations. Les besoins exprimes couvrent deux publics :

- le **personnel** (administrateur, manager, receptionniste) qui utilise un back-office Windows ;
- les **clients** qui reservent en ligne via un site web.

Le projet doit egalement produire des bons de reservation PDF avec QR Code, envoyer des confirmations par e-mail, conserver des logs et permettre l'import/export des donnees.

## 2. Objectifs

1. Construire une application .NET complete, maintenable et testable.
2. Separer les responsabilites avec une architecture en couches.
3. Utiliser Entity Framework Core avec SQL Server Express.
4. Fournir une authentification par roles.
5. Couvrir les operations CRUD, la recherche, le filtrage, le tri et la pagination.
6. Integrer PDF, QR Code, e-mail asynchrone, logs, Excel/CSV.
7. Livrer le code source, ce rapport et une presentation.

## 3. Architecture

```text
Domain          Entites metier et enumerations (aucune dependance technique)
   ^
Application     DTOs, interfaces, services metier, regles de pagination/tri
   ^
Infrastructure  EF Core, Identity stores, PDF, QR, SMTP, Excel/CSV, Serilog
   ^
Web / Desktop   ASP.NET Core MVC (front) et WPF MVVM (back)
```

Cette architecture permet de reutiliser exactement la meme logique metier dans les deux interfaces. Les services sont enregistres dans un conteneur DI commun (`AddApplication`, `AddInfrastructure`).

## 4. Modele de donnees

Les entites principales sont :

| Entite | Role |
|---|---|
| `Client` | profil client (nom, email, telephone, adresse) |
| `Employee` | employe de l'hotel, lie eventuellement a un compte Identity |
| `ApplicationUser` | compte Identity avec role et lien optionnel vers Client/Employee |
| `RoomType` | type de chambre (nom, capacite, tarif de base, description) |
| `Room` | chambre physique (numero, etage, statut, type) |
| `RoomImage` | image associee a un type de chambre |
| `SeasonalRate` | tarif saisonnier par type de chambre et periode |
| `Reservation` | reservation (client, chambre, dates, statut, montant, QR token) |
| `Payment` | paiement lie a une reservation |
| `Alert` | alerte interne (nouvelle reservation, check-in/out, etc.) |

Relations principales : un `RoomType` a plusieurs `Room`, `RoomImage` et `SeasonalRate` ; une `Reservation` relie un `Client` et une `Room` et possede des `Payment`.

## 5. Back-office WPF (MVVM)

- Connexion avec roles (Admin / Manager / Receptionist).
- Tableau de bord : reservations, revenus, alertes.
- CRUD : clients, employes, types de chambres, chambres, images, tarifs saisonniers.
- Recherche, filtrage, tri, pagination.
- Reservations : creation, confirmation, check-in, check-out, annulation.
- Paiements : creation, marquer paye, remboursement.
- Alertes : creation, lecture, suppression.
- Export/import Excel et CSV.
- Bon PDF et QR Code, envoi manuel de l'e-mail de confirmation.

## 6. Front-office Web (MVC)

- Inscription / connexion client.
- Consultation des chambres et disponibilites.
- Reservation avec controle de chevauchement et calcul du prix (tarifs saisonniers).
- E-mail de confirmation asynchrone avec PDF joint.
- Consultation des reservations, PDF et QR Code.
- Annulation.
- Interface responsive moderne en HTML/CSS/JS vanilla (sans framework).

## 7. Services techniques

- **EF Core / SQL Server Express** : persistance et requetes LINQ.
- **ASP.NET Core Identity** : authentification et roles.
- **QuestPDF** : bon de reservation PDF.
- **QRCoder** : QR Code PNG.
- **MailKit/MimeKit** : envoi SMTP (capture locale par defaut).
- **ClosedXML** : export/import Excel.
- **Serilog** : logs fichiers.

## 8. Securite et bonnes pratiques

- Mots de passe hashes par Identity.
- Roles separes (client / personnel).
- Portail web reserve aux clients ; back-office reserve au personnel.
- Validation des donnees cote serveur.
- Pas de secrets SMTP commites (variables d'environnement).

## 9. Verification

- Build : `dotnet build HotelReservation.slnx` (0 avertissement, 0 erreur).
- Parcours web verifie : navigation, login client, reservation, PDF, QR, e-mail local.
- Presentation : `docs/Presentation.pptx` (12 slides).

## 10. Limites et ameliorations

- Ajouter des migrations EF Core (`dotnet ef migrations`).
- Ajouter des tests unitaires/integration.
- Ajouter un deploiement Docker/CI complet.
- Ajouter la gestion fine des permissions par ecran dans le back-office.
