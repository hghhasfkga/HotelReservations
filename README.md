# Hotel Reservation - Projet .NET complet

Application de gestion hoteliere composee de :

- un **back-office WPF MVVM** pour le personnel ;
- un **front-office ASP.NET Core MVC** pour les clients ;
- une **couche metier** reutilisable ;
- un **acces aux donnees EF Core / SQL Server Express** ;
- une **authentification ASP.NET Core Identity** avec roles ;
- la generation de **PDF**, de **QR Code**, l'envoi d'e-mails, les **logs**, et l'**import/export Excel & CSV**.

## 1. Structure de la solution

```text
HotelReservation/
  HotelReservation.slnx
  README.md
  LICENSE
  .editorconfig
  .gitattributes
  .github/
  docs/
    RAPPORT.md
    PRESENTATION.md
    Presentation.pptx
    generate-presentation.ps1
  scripts/
    run.ps1
  tools/
    HotelReservation.SmtpDevServer/
  src/
    HotelReservation.Domain/          Entites, enumerations
    HotelReservation.Application/     DTOs, services metier, interfaces
    HotelReservation.Infrastructure/  EF Core, Identity, PDF/QR/email/Excel/CSV, logs
    HotelReservation.Web/             MVC front-office (client)
    HotelReservation.Desktop/         WPF back-office MVVM (personnel)
```

## 2. Prerequis

- .NET 10 SDK
- SQL Server Express (instance `SQLEXPRESS`) - Windows Authentication
- PowerShell 5+ (optionnel, pour regenerer `docs/Presentation.pptx`)

## 3. Configuration de la base de donnees

La chaine de connexion utilisee dans `appsettings.json` (Web et Desktop) est :

```json
"ConnectionStrings": {
  "Default": "Server=.\\SQLEXPRESS;Database=HotelReservation;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Au premier demarrage, `DbInitializer` :

1. cree la base avec `EnsureCreatedAsync()` ;
2. cree les roles `Admin`, `Manager`, `Receptionist`, `Client` ;
3. insere des donnees de demonstration (clients, types de chambres, chambres, tarifs, reservations, paiements, alertes, employes) ;
4. cree les comptes de demonstration ci-dessous.

> Si le schema change pendant le developpement, supprimez la base puis relancez l'application :
> `sqlcmd -S .\SQLEXPRESS -E -Q "IF DB_ID('HotelReservation') IS NOT NULL DROP DATABASE [HotelReservation]"`

## 4. Comptes de demonstration

| Role | E-mail | Mot de passe | Acces |
|---|---|---|---|
| Admin | `admin@hotel.demo` | `Admin@123` | Desktop |
| Manager | `manager@hotel.demo` | `Manager@123` | Desktop |
| Reception | `reception@hotel.demo` | `Reception@123` | Desktop |
| Client | `client@hotel.demo` | `Client@123` | Web |

> Le front-office Web est reserve aux comptes **Client**. Les comptes Admin, Manager et Reception utilisent uniquement le back-office WPF.

## 5. Build et execution

Depuis la racine du projet :

```powershell
dotnet restore HotelReservation.slnx
dotnet build HotelReservation.slnx
```

### Front-office MVC (clients)

```powershell
dotnet run --project src/HotelReservation.Web/HotelReservation.Web.csproj --urls http://127.0.0.1:5032
```

Ouvrir ensuite `http://127.0.0.1:5032`.

Routes principales :

- `/` - accueil
- `/Rooms` - types de chambres
- `/Rooms/Availability` - recherche de disponibilite
- `/Reservations/Create` - reserver (client connecte)
- `/Reservations/Mine` - mes reservations
- `/Reservations/Pdf/{id}` - bon de reservation PDF
- `/Reservations/Qr/{id}` - QR Code PNG
- `/Account/Register`, `/Account/Login`

### Back-office WPF (personnel)

```powershell
dotnet run --project src/HotelReservation.Desktop/HotelReservation.Desktop.csproj
```

Ecrans disponibles : tableau de bord, clients, chambres & tarifs, reservations, paiements, employes, utilisateurs (admin), alertes, import/export.

## 6. Fonctionnalites

### Back-office WPF (MVVM)

- connexion avec roles ;
- tableau de bord (reservations, clients, chambres, revenus, alertes) ;
- CRUD clients, employes, types de chambres, chambres, images, tarifs saisonniers ;
- creation automatique d'un compte web Identity (role Client) lors de la creation d'un client, avec mot de passe genere ou saisi ; option pour ne pas creer de compte ;
- gestion des comptes du personnel (creation, roles Admin/Manager/Receptionniste, activation/desactivation, liaison a un employe) ;
- recherche, filtrage, tri et pagination ;
- recherche de disponibilite ;
- creation et suivi des reservations (confirmation, check-in, check-out, annulation) ;
- gestion des paiements (creation, marquer paye, remboursement) ;
- alertes (creation, lecture, suppression) ;
- export/import Excel et CSV ;
- telechargement du bon PDF et du QR Code ;
- envoi manuel de l'e-mail de confirmation ;
- deconnexion.

### Front-office MVC

- inscription d'un client avec creation du compte Identity ;
- connexion / deconnexion ;
- consultation des chambres et disponibilite ;
- reservation avec controle de chevauchement et calcul du prix (tarifs saisonniers) ;
- envoi asynchrone de l'e-mail de confirmation avec PDF joint ;
- consultation des reservations, PDF et QR Code ;
- annulation d'une reservation ;
- interface responsive moderne en **HTML/CSS/JS vanilla** (sans framework frontend).

### Technique

- Entity Framework Core + SQL Server Express ;
- ASP.NET Core Identity (cles `int`) ;
- Serilog (fichiers `logs/web-.log` et `logs/desktop-.log`) ;
- QuestPDF pour les bons de reservation ;
- QRCoder pour les QR Codes ;
- MailKit/MimeKit pour SMTP ;
- ClosedXML pour Excel, parser CSV ;
- CommunityToolkit.Mvvm pour WPF.

## 7. Configuration SMTP (local, sans Gmail)

Par defaut, le projet utilise un serveur SMTP local de capture sur `127.0.0.1:2525`. Aucun compte Gmail ni boite mail reelle n'est necessaire : chaque confirmation est enregistree dans `logs/emails/*.eml` avec le bon de reservation PDF joint.

Demarrer le serveur de capture depuis la racine du projet :

```powershell
dotnet run --project tools/HotelReservation.SmtpDevServer/HotelReservation.SmtpDevServer.csproj -- logs/emails 2525
```

Puis creer une reservation depuis le front-office ou le back-office. Ouvrez le fichier `.eml` genere avec Windows Mail/Outlook/Thunderbird pour voir le message et la piece jointe.

Pour utiliser un vrai SMTP plus tard, ne mettez pas de mot de passe dans `appsettings.json`. Utilisez des variables d'environnement :

```powershell
$env:HOTEL_SMTP_HOST = "smtp.gmail.com"
$env:HOTEL_SMTP_PORT = "587"
$env:HOTEL_SMTP_SSL = "true"
$env:HOTEL_SMTP_USER = "votre-adresse@gmail.com"
$env:HOTEL_SMTP_PASSWORD = "votre-mot-de-passe-application"
$env:HOTEL_SMTP_FROM = "votre-adresse@gmail.com"
$env:HOTEL_SMTP_FROM_NAME = "Hotel Reservation"
```

`HOTEL_SMTP_SSL=true` utilise STARTTLS sur le port 587 et SSL/TLS implicite sur le port 465. Les identifiants ne doivent jamais etre commites dans Git.

## 8. Verifications effectuees

- `dotnet build HotelReservation.slnx` : **0 warning, 0 erreur**.
- Demarrage web avec creation du schema et seed SQL Server Express.
- Navigation web verifiee : accueil, chambres, disponibilite, login, reservation, details, PDF, QR.
- Connexion client, creation de reservation : PDF/QR generes et e-mail capture en local (`.eml`).
- Comptes de demonstration et roles verifies.
- `docs/Presentation.pptx` valide (Open XML Validator) et ouvert dans PowerPoint (12 slides).

## 9. Limites connues

- Le schema est cree avec `EnsureCreatedAsync()` ; aucune migration EF Core n'est fournie.
- Sans serveur SMTP local ou distant, les e-mails ne sont pas envoyes ; l'echec est journalise et la reservation reste valide.
- Les images des chambres sont des fichiers de demonstration dans `wwwroot/images`.
- Le back-office WPF necessite Windows.

## 10. Depot GitHub

Depot : **https://github.com/hghhasfkga/HotelReservations**
