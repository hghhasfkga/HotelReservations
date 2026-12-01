# Hotel Reservation — projet .NET complet

Application de gestion hôtelière composée de :

- un **back-office WPF MVVM** pour le personnel ;
- un **front-office ASP.NET Core MVC** pour les clients ;
- une **couche métier** réutilisable ;
- un **accès aux données EF Core / SQL Server Express** ;
- une **authentification ASP.NET Core Identity** avec rôles ;
- la génération de **PDF**, de **QR Code**, l'envoi d'e-mails, les **logs**, et l'**import/export Excel & CSV**.

## 1. Structure de la solution

```text
HotelReservation/
├── HotelReservation.slnx
├── README.md
├── docs/
│   ├── RAPPORT.md
│   ├── PRESENTATION.md
│   ├── Presentation.pptx          (généré par docs/generate-presentation.ps1)
│   └── generate-presentation.ps1
└── src/
    ├── HotelReservation.Domain/       Entités, énumérations
    ├── HotelReservation.Application/  DTOs, services métier, interfaces
    ├── HotelReservation.Infrastructure/ EF Core, Identity stores, PDF/QR/email/Excel/CSV, logs
    ├── HotelReservation.Web/          MVC front-office
    └── HotelReservation.Desktop/      WPF back-office MVVM
```

## 2. Prérequis

- .NET 10 SDK
- SQL Server Express (instance `SQLEXPRESS`) — Windows Authentication
- Git (facultatif)
- PowerShell 5+ (facultatif, pour régénérer `docs/Presentation.pptx` — aucun Office requis)

## 3. Configuration de la base de données

La chaîne de connexion utilisée dans `appsettings.json` (Web et Desktop) est :

```json
"ConnectionStrings": {
  "Default": "Server=.\\SQLEXPRESS;Database=HotelReservation;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Au premier démarrage, `DbInitializer` :

1. crée la base avec `EnsureCreatedAsync()` ;
2. crée les rôles `Admin`, `Manager`, `Receptionist`, `Client` ;
3. insère des données de démonstration (clients, types de chambres, chambres, tarifs, réservations, paiements, alertes, employés) ;
4. crée les comptes de démonstration ci-dessous.

> Si le schéma change pendant le développement, supprimez la base puis relancez l'application :
> `sqlcmd -S .\SQLEXPRESS -E -Q "IF DB_ID('HotelReservation') IS NOT NULL DROP DATABASE [HotelReservation]"`

## 4. Comptes de démonstration

| Rôle | E-mail | Mot de passe |
|---|---|---|
| Admin | `admin@hotel.demo` | `Admin@123` |
| Manager | `manager@hotel.demo` | `Manager@123` |
| Réception | `reception@hotel.demo` | `Reception@123` |
| Client | `client@hotel.demo` | `Client@123` |

## 5. Build et exécution

Depuis le dossier `HotelReservation/` :

```powershell
dotnet restore HotelReservation.slnx
dotnet build HotelReservation.slnx
```

### Front-office MVC

```powershell
dotnet run --project src/HotelReservation.Web/HotelReservation.Web.csproj
```

Ouvrir ensuite `http://localhost:5032`.

Routes principales :

- `/` — accueil
- `/Rooms` — types de chambres
- `/Rooms/Availability` — recherche de disponibilité
- `/Reservations/Create` — réserver (client connecté)
- `/Reservations/Mine` — mes réservations
- `/Reservations/Pdf/{id}` — bon de réservation PDF
- `/Reservations/Qr/{id}` — QR Code PNG
- `/Account/Register`, `/Account/Login`

### Back-office WPF

```powershell
dotnet run --project src/HotelReservation.Desktop/HotelReservation.Desktop.csproj
```

Écrans disponibles : tableau de bord, clients, chambres & tarifs, réservations, paiements, employés, alertes, import/export clients et réservations.

## 6. Fonctionnalités

### Back-office WPF (MVVM)

- connexion avec rôles ;
- tableau de bord (réservations, clients, chambres, revenus, alertes) ;
- CRUD clients, employés, types de chambres, chambres, images, tarifs saisonniers ;
- recherche, filtrage, tri et pagination ;
- recherche de disponibilité ;
- création et suivi des réservations (confirmation, check-in, check-out, annulation) ;
- gestion des paiements (création, marquer payé, remboursement) ;
- alertes (création, lecture, suppression) ;
- export/import Excel et CSV ;
- téléchargement du bon PDF et du QR Code ;
- envoi manuel de l'e-mail de confirmation ;
- déconnexion.

### Front-office MVC

- inscription d'un client avec création du compte Identity ;
- connexion / déconnexion ;
- consultation des chambres et disponibilité ;
- réservation avec contrôle de chevauchement et calcul du prix (tarifs saisonniers) ;
- envoi asynchrone de l'e-mail de confirmation avec PDF joint ;
- consulération des réservations, PDF et QR Code ;
- annulation d'une réservation.

### Technique

- Entity Framework Core + SQL Server Express ;
- ASP.NET Core Identity (clés `int`) ;
- Serilog (fichiers `logs/web-.log` et `logs/desktop-.log`) ;
- QuestPDF pour les bons de réservation ;
- QRCoder pour les QR Codes ;
- MailKit/MimeKit pour SMTP ;
- ClosedXML pour Excel, parser CSV maison ;
- CommunityToolkit.Mvvm pour WPF.

## 7. Configuration SMTP

Par défaut le SMTP est vide : les e-mails ne sont pas envoyés et un avertissement est écrit dans les logs.

Dans `appsettings.json` :

```json
"Email": {
  "SmtpHost": "smtp.example.com",
  "SmtpPort": 587,
  "EnableSsl": false,
  "User": "user@example.com",
  "Password": "secret",
  "FromAddress": "noreply@hotel.demo",
  "FromName": "Hotel Reservation"
}
```

## 8. Vérifications effectuées

- `dotnet build HotelReservation.slnx` → **0 warning, 0 error**.
- Démarrage web avec création du schéma et seed SQL Server Express.
- `GET /`, `/Account/Login`, `/Rooms`, `/Rooms/Availability` → **200**.
- `GET /Reservations/Mine` non authentifié → **302** vers `/Account/Login`.
- Connexion client, création de réservation → **302** vers les détails.
- `GET /Reservations/Pdf/{id}` → **200 application/pdf** (~70 Ko).
- `GET /Reservations/Qr/{id}` → **200 image/png**.
- Comptage après seed : 4 utilisateurs, 3 clients, 3 types, 10 chambres, réservations, paiements et alertes présents.
- `docs/Presentation.pptx` validé avec Open XML Validator (**0 erreur**) et ouvert dans PowerPoint (**12 slides**).

## 9. Limites connues

- Le schéma est créé avec `EnsureCreatedAsync()` ; aucune migration EF Core n'est fournie.
- Le SMTP doit être configuré pour recevoir les e-mails.
- Les images des chambres sont des SVG de démonstration dans `wwwroot/images`.
- Les rôles ne sont pas encore utilisés pour masquer des boutons dans le back-office.

## 10. GitHub

Dépôt : **https://github.com/hghhasfkga/HotelReservations**

```powershell
cd HotelReservation
git init
git add .
git commit -m "Initial commit - Hotel Reservation"
git remote add origin https://github.com/<USER>/<REPO>.git
git branch -M main
git push -u origin main
```

Le lien GitHub final dépend du compte et du dépôt créés côté utilisateur.
