# Rapport de projet — Hotel Reservation

## 1. Contexte

Une chaîne hôtelière souhaite informatiser la gestion de ses réservations. Les besoins exprimés couvrent deux publics :

- le **personnel** (administrateur, manager, réceptionniste) qui utilise un back-office Windows ;
- les **clients** qui réservent en ligne via un site web.

Le projet doit également produire des bons de réservation PDF avec QR Code, envoyer des confirmations par e-mail, conserver des logs et permettre l'import/export des données.

## 2. Objectifs

1. Construire une application .NET complète, maintenable et testable.
2. Séparer les responsabilités avec une architecture en couches.
3. Utiliser Entity Framework Core avec SQL Server Express.
4. Fournir une authentification par rôles.
5. Couvrir les opérations CRUD, la recherche, le filtrage, le tri et la pagination.
6. Intégrer PDF, QR Code, e-mail asynchrone, logs, Excel/CSV.
7. Livrer le code source, ce rapport et une présentation.

## 3. Architecture

```text
Domain          Entités métier et énumérations (aucune dépendance technique)
   ^
Application     DTOs, interfaces, services métier, règles de pagination/tri
   ^
Infrastructure  EF Core, Identity stores, PDF, QR, SMTP, Excel/CSV, Serilog
   ^
Web / Desktop   ASP.NET Core MVC (front) et WPF MVVM (back)
```

Cette architecture permet de réutiliser exactement la même logique métier dans les deux interfaces. Les services sont enregistrés dans un conteneur DI commun (`AddApplication`, `AddInfrastructure`).

## 4. Modèle de données

Les entités principales sont :

| Entité | Rôle |
|---|---|
| `ApplicationUser` | Utilisateur Identity (rôle, client associé) |
| `Client` | Coordonnées du client |
| `Employee` | Personnel de l'hôtel, éventuellement lié à un utilisateur |
| `RoomType` | Type de chambre, capacité, prix de base, taille |
| `RoomImage` | Images d'un type de chambre |
| `SeasonalRate` | Tarif saisonnier |
| `Room` | Chambre physique, étage, statut |
| `Reservation` | Séjour, client, chambre, dates, statut, montant, token QR |
| `Payment` | Paiement lié à une réservation |
| `Alert` | Notification pour le personnel |

Les relations sont configurées avec EF Core Fluent API (`EntityConfigurations.cs`), avec une précision décimale `decimal(18,2)` et des contraintes d'unicité.

## 5. Implémentation

### 5.1 Couche Application

Les services (`ClientService`, `RoomService`, `ReservationService`, `PaymentService`, `EmployeeService`, `AlertService`, `DashboardService`, `AuthService`) encapsulent les règles métier :

- contrôle de disponibilité d'une chambre sur une période ;
- calcul du prix nuit par nuit avec tarifs saisonniers ;
- transitions de statut : en attente → confirmée → en séjour → terminée ;
- création d'alertes automatiques ;
- envoi asynchrone de l'e-mail après création d'une réservation.

La recherche, le tri et la pagination sont générés dynamiquement avec des expressions LINQ (`QueryableExtensions`).

### 5.2 Back-office WPF

Le back-office suit le pattern MVVM avec `CommunityToolkit.Mvvm` :

- `LoginView` / `LoginViewModel` ;
- `MainWindow` / `MainViewModel` (navigation) ;
- vues et view models : tableau de bord, clients, chambres, réservations, paiements, employés, alertes.

La navigation crée un scope DI par écran. Les fichiers Excel/CSV sont choisis via `FileDialogService`. Le QR Code est converti en image WPF via un converter.

### 5.3 Front-office MVC

Le front-office propose :

- inscription et connexion ;
- liste des types de chambres et recherche de disponibilité ;
- création de réservation ;
- consultation des réservations du client ;
- téléchargement du bon PDF et du QR Code ;
- annulation.

Les actions sensibles utilisent le token antiforgery et les contrôleurs sont protégés par `[Authorize]`.

### 5.4 Services techniques

| Service | Technologie |
|---|---|
| PDF | QuestPDF |
| QR Code | QRCoder |
| E-mail | MailKit + MimeKit |
| Excel | ClosedXML |
| CSV | Parser custom |
| Logs | Serilog fichier quotidien |
| Base | EF Core 10 + SQL Server Express |

## 6. Installation

Voir le `README.md` à la racine. En résumé :

```powershell
dotnet restore HotelReservation.slnx
dotnet build HotelReservation.slnx
dotnet run --project src/HotelReservation.Web/HotelReservation.Web.csproj
dotnet run --project src/HotelReservation.Desktop/HotelReservation.Desktop.csproj
```

La base `HotelReservation` est créée automatiquement sur l'instance `SQLEXPRESS`.

## 7. Tests réalisés

| Test | Résultat |
|---|---|
| Build de la solution complète | 0 erreur, 0 avertissement |
| Création du schéma SQL Server Express | OK |
| Seed des rôles, utilisateurs et données de démo | OK |
| Accès aux pages publiques (`/`, `/Rooms`, `/Rooms/Availability`) | HTTP 200 |
| Protection de `/Reservations/Mine` | HTTP 302 vers login |
| Connexion avec `client@hotel.demo` | HTTP 302 |
| Création d'une réservation | HTTP 302 vers détails |
| Génération du PDF | HTTP 200, `application/pdf` |
| Génération du QR Code | HTTP 200, `image/png` |
| Logs applicatifs | fichiers `web-.log` / `desktop-.log` |

## 8. Résultats

L'application répond à l'ensemble des besoins fonctionnels : gestion hôtelière complète côté personnel, réservation en ligne côté client, documents PDF/QR, e-mails, logs, import/export et tableaux de bord. La séparation en couches rend le code réutilisable et facilite les évolutions.

## 9. Limites et améliorations possibles

- Remplacer `EnsureCreatedAsync()` par des migrations EF Core pour les environnements de production.
- Ajouter des tests unitaires et d'intégration automatisés.
- Masquer les écrans selon les rôles dans le back-office.
- Remplacer les images SVG de démonstration par de vraies photos.
- Configurer un serveur SMTP réel pour les confirmations.
- Ajouter un tableau de bord graphique avec courbes de revenus.

## 10. Conclusion

Le projet livré est une base complète et cohérente pour une application hôtelière .NET. Il combine WPF, ASP.NET Core MVC, EF Core, Identity et services techniques dans une architecture propre. Les vérifications effectuées confirment que le cycle complet inscription → connexion → réservation → PDF/QR fonctionne sur SQL Server Express.
