# Brief projet — « Hotel Reservation »

> Document autoportant destiné à une IA (Claude) pour produire un **cahier des charges**, un **rapport** et une **présentation**.
> Toutes les informations ci-dessous décrivent le projet réel. Ne pas inventer de fonctionnalités absentes.

## 1. Identité du projet

- **Nom** : Hotel Reservation
- **Type** : mini-projet .NET (gestion hôtelière complète)
- **Dépôt GitHub** : https://github.com/hghhasfkga/HotelReservations (branche `main`)
- **Échéance** : 13/12/2026
- **Équipe** : 4 étudiants (noms à compléter par l'équipe)
- **Stack** : .NET 10, C# 13, WPF (back-office), ASP.NET Core MVC (front-office), EF Core 10, SQL Server Express, ASP.NET Core Identity
- **Solution** : `HotelReservation.slnx` (nouveau format de solution .NET)

## 2. Objectif et périmètre

Informatiser la gestion d'un hôtel avec deux publics :

1. **Personnel** (Admin, Manager, Réceptionniste) → back-office desktop **WPF MVVM**.
2. **Clients** → front-office web **ASP.NET Core MVC** (HTML/CSS/JS vanilla, aucun framework JS).

Fonctions couvertes : gestion des clients, employés et comptes utilisateurs, types de chambres / chambres / images / tarifs saisonniers, disponibilité, réservations et suivi des statuts, paiements, alertes, tableaux de bord, import/export Excel & CSV, QR Code, PDF du bon de réservation avec QR, e-mail de confirmation, logs, authentification par rôles, recherche/filtre/tri/pagination.

## 3. Architecture (4 couches + 2 applications + 1 outil)

```text
Domain          Entités métier, énumérations, aucune dépendance technique
   ^
Application     DTOs, interfaces, services métier, règles de pagination/tri, DI
   ^
Infrastructure  EF Core + SQL Server, Identity stores, PDF, QR, SMTP, Excel/CSV, Serilog
   ^
Web             ASP.NET Core MVC (front-office client)
Desktop         WPF MVVM (back-office personnel)
```

Projets de la solution :

| Projet | Rôle | Dépendances |
|---|---|---|
| `HotelReservation.Domain` | Entités, enums | — |
| `HotelReservation.Application` | DTOs, interfaces, services, DI | Domain |
| `HotelReservation.Infrastructure` | EF Core, Identity, PDF, QR, e-mail, Excel/CSV, logs | Application |
| `HotelReservation.Web` | MVC front-office | Application + Infrastructure |
| `HotelReservation.Desktop` | WPF MVVM back-office | Application + Infrastructure |
| `tools/HotelReservation.SmtpDevServer` | Serveur SMTP local de capture (`.eml`) | — |

Patterns : Repository + Unit of Work, DI, MVVM (CommunityToolkit.Mvvm), DTOs, services applicatifs.

## 4. Modèle de données

Entités (toutes avec `Id` et audit de base via `Entity`) :

- **Client** : FirstName, LastName, Email, Phone, IdentityNumber?, Address?, City?, Notes? ; 1..N Reservation
- **Employee** : FirstName, LastName, Position, Phone?, IsActive, UserId? (lien compte Identity) ; 0..1 ApplicationUser
- **ApplicationUser** : IdentityUser&lt;int&gt;, FullName, ClientId?, CreatedAt ; 0..1 Client
- **RoomType** : Name, Description?, Capacity, BasePrice, SizeSqm?, IsActive ; N RoomImage, N SeasonalRate, N Room
- **RoomImage** : RoomTypeId, FileName, Url?, Caption?, IsPrimary
- **SeasonalRate** : RoomTypeId, Name, StartDate, EndDate, Price
- **Room** : Number, Floor, RoomTypeId, Status (Available/Occupied/Cleaning/Maintenance), IsActive, Notes? ; N Reservation
- **Reservation** : Code, ClientId, RoomId, CheckIn, CheckOut, Guests, Status, TotalAmount, Notes?, QrToken, ConfirmedAt?, CancelledAt?, CreatedByUserId? ; N Payment
- **Payment** : ReservationId, Amount, Method, Status, TransactionReference?, PaidAt?, Notes?
- **Alert** : Title, Message, Level (Info/Warning/Critical), IsRead, ReadAt?, ReservationId?

Énumérations : `ReservationStatus` (Pending, Confirmed, CheckedIn, CheckedOut, Cancelled), `PaymentStatus` (Pending, Paid, Refunded, Failed), `PaymentMethod` (Cash, Card, BankTransfer, Online), `RoomStatus` (Available, Occupied, Cleaning, Maintenance), `AlertLevel` (Info, Warning, Critical), `UserRole` (Admin, Manager, Receptionist, Client).

Configuration Fluent API : contraintes, index, decimal(18,2), relations et suppressions.

## 5. Back-office WPF (rôles personnel)

Écrans (MVVM, navigation par ViewModel) :

1. **Connexion** : e-mail + mot de passe, refus des comptes clients.
2. **Tableau de bord** : réservations totales/confirmées, clients, chambres totales/disponibles/occupées, revenus du jour et du mois, encours, alertes non lues, dernières réservations.
3. **Clients** : CRUD, recherche (nom/e-mail/téléphone), tri, pagination.
4. **Chambres & tarifs** : CRUD types de chambres, chambres, images, tarifs saisonniers ; recherche de disponibilité.
5. **Réservations** : création, confirmation, check-in, check-out, annulation, suppression ; filtres statut + période, tri, pagination ; QR et PDF ; renvoi manuel de l'e-mail de confirmation.
6. **Paiements** : création, marquer payé, remboursement, suppression ; filtre par réservation, tri, pagination.
7. **Employés** : CRUD des fiches employés (nom, poste, téléphone, actif) + lien vers compte utilisateur.
8. **Utilisateurs & rôles** (Admin uniquement) : création de comptes du personnel, attribution Admin/Manager/Réceptionniste, activation/désactivation, liaison optionnelle à un employé. Un utilisateur ne peut pas désactiver son propre compte.
9. **Alertes** : création, lecture, marquage lu, suppression.
10. **Import/Export** : clients et réservations aux formats Excel (`.xlsx`) et CSV.

## 6. Front-office Web (clients uniquement, MVC)

- **Accueil** : présentation, mise en avant des types de chambres.
- **Compte** : inscription, connexion, déconnexion ; les comptes personnel sont refusés côté web.
- **Chambres** : liste paginée, recherche/filtre, détails d'un type de chambre et de ses images.
- **Disponibilité** : recherche par dates et nombre de personnes.
- **Réservations** : création (contrôle de disponibilité et de capacité), liste « Mes réservations » paginée, détails, annulation, téléchargement **PDF** et **QR**.
- **E-mail** : confirmation de réservation avec PDF joint après création.
- Design : CSS/JS faits main (`wwwroot/css/site.css`, `wwwroot/js/site.js`), responsive, **sans Bootstrap/jQuery/React**.

## 7. Services techniques

- **EF Core 10 / SQL Server Express** : `AppDbContext`, configurations Fluent API, `DbInitializer` (`EnsureCreatedAsync` + seed).
- **Identity** : rôles Admin/Manager/Receptionist/Client, hachage des mots de passe, verrouillage de compte pour désactivation.
- **PDF** : QuestPDF (`ReportService`) — bon de réservation avec QR intégré, téléchargeable depuis desktop et web.
- **QR Code** : QRCoder (`QrCodeService`) — payload `HOTEL|code|token|checkin|checkout`.
- **E-mail** : MailKit/MimeKit (`EmailService`), envoi asynchrone, PDF joint ; capture locale via SMTP `127.0.0.1:2525` qui écrit des `.eml` dans `logs/emails`.
- **Excel/CSV** : ClosedXML + sérialisation CSV maison (`DataExchangeService`).
- **Logs** : Serilog fichiers (`logs/web-*.log`, `logs/desktop-*.log`).
- **Pagination/tri/recherche** : `PagedQuery`/`PagedResult`, `QueryableExtensions` (tri dynamique, recherche).

## 8. Règles métier clés

- `CheckOut` strictement postérieur à `CheckIn` ; au moins 1 client.
- Capacité : `Guests` ≤ capacité du type de chambre.
- Disponibilité : refus si une réservation non annulée/terminée chevauche la période.
- Prix : somme des prix **par nuit**, en appliquant les tarifs saisonniers (`GetNightlyPriceAsync`), minimum 1 nuit.
- Statuts : Pending → Confirmed → CheckedIn → CheckedOut ; annulation possible ; check-in réservé aux réservations confirmées ; check-out aux réservations en cours.
- Les réservations `Pending` dont le `CheckOut` est dépassé sont automatiquement annulées (`MarkExpiredPendingAsync`).
- Alertes automatiques à la création, confirmation, check-in, check-out et annulation.
- L'échec d'envoi d'e-mail est journalisé mais ne bloque pas la réservation.
- Un compte désactivé ne peut plus se connecter.

## 9. Sécurité et rôles

- Mots de passe hachés par ASP.NET Core Identity.
- Web réservé aux clients ; desktop réservé au personnel.
- Autorisation MVC (`[Authorize]`), vérification de propriété des réservations côté client.
- Validation serveur des données.
- Aucun secret SMTP commité (configuration/variables).

## 10. Données de démonstration

Comptes :

| Rôle | E-mail | Mot de passe | Accès |
|---|---|---|---|
| Admin | `admin@hotel.demo` | `Admin@123` | Desktop |
| Manager | `manager@hotel.demo` | `Manager@123` | Desktop |
| Réceptionniste | `reception@hotel.demo` | `Reception@123` | Desktop |
| Client | `client@hotel.demo` | `Client@123` | Web |

Seed : 3 clients, 3 types de chambres (Standard, Double, Suite), 10 chambres (101–104, 201–204, 301–302), 1 tarif saisonnier, 2 réservations, 2 paiements, 2 alertes, 2 employés, 4 comptes.

## 11. Configuration et lancement

Prérequis : .NET 10 SDK, SQL Server Express (instance `SQLEXPRESS`, authentification Windows), PowerShell (optionnel).

```powershell
# Compilation
dotnet build HotelReservation.slnx

# SMTP local (capture des e-mails)
dotnet run --project tools/HotelReservation.SmtpDevServer -- logs/emails 2525

# Front-office web
dotnet run --project src/HotelReservation.Web --urls http://127.0.0.1:5032

# Back-office desktop (Windows)
dotnet run --project src/HotelReservation.Desktop
```

Chaîne de connexion : `Server=.\SQLEXPRESS;Database=HotelReservation;Trusted_Connection=True;TrustServerCertificate=True;`

URL web : `http://127.0.0.1:5032/` — e-mails capturés : `logs/emails`.

## 12. Structure du dépôt

```text
HotelReservation/
  HotelReservation.slnx
  README.md / LICENSE / .editorconfig / .gitattributes
  docs/            RAPPORT.md, PRESENTATION.md, Presentation.pptx, generate-presentation.ps1
  scripts/         run.ps1
  tools/           HotelReservation.SmtpDevServer
  src/             Domain, Application, Infrastructure, Web, Desktop
```

## 13. Livrables déjà présents

- `docs/RAPPORT.md` : rapport (contexte, objectifs, architecture, modèle, fonctionnalités, conformité, mise en œuvre).
- `docs/PRESENTATION.md` + `docs/Presentation.pptx` : présentation 12 slides générée par script.
- `README.md` : installation, comptes, fonctionnalités, dépôt GitHub.
- Code source complet et fonctionnel ; build **0 avertissement / 0 erreur**.

## 14. Limites connues (à mentionner honnêtement)

- Pas de migrations EF Core : schéma créé par `EnsureCreatedAsync` (suffisant pour la démo, à migrer pour la production).
- Pas de projet de tests automatisés (vérifications manuelles + test d'intégration ponctuel).
- E-mail asynchrone (`async/await`) mais envoyé pendant la création de réservation, pas via une file d'attente.
- Noms des 4 membres de l'équipe à compléter.

## 15. Ce que l'IA doit produire

### A. Cahier des charges
Structure attendue : contexte et problématique, acteurs et rôles, périmètre (inclus/exclus), exigences fonctionnelles par module (avec critères d'acceptation), exigences non fonctionnelles (sécurité, performance, ergonomie, fiabilité, maintenabilité), contraintes techniques, livrables, planning et répartition sur 4 personnes.

### B. Rapport
Structure attendue : page de garde, sommaire, introduction, cahier des charges, conception (architecture, diagrammes de cas d'utilisation, classes, séquence, modèle de données), implémentation (captures/description des écrans, extraits de code commentés), tests et résultats, difficultés rencontrées, perspectives, conclusion, annexes (comptes, commandes).

### C. Présentation
12 à 15 slides : titre, contexte/objectifs, cahier des charges, architecture, modèle de données, back-office WPF, front-office web, sécurité/Identity, PDF/QR/e-mail/import-export/logs, démonstration, tests, limites/perspectives, conclusion, questions.

### Contraintes de rédaction
- Rédiger en **français**, ton académique et clair.
- Ne décrire que les fonctionnalités réellement présentes (voir sections 5–8).
- Utiliser les vrais noms de projets, classes, comptes et commandes.
- Mentionner explicitement les limites de la section 14.
- Pour les diagrammes, fournir du **Mermaid** (cas d'utilisation, classes, séquence) réutilisable.
