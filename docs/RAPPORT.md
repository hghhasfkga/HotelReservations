# Rapport de projet - Hotel Reservation

## 1. Contexte

Une chaine hoteliere souhaite informatiser la gestion de ses reservations. Les besoins exprimes couvrent deux publics :

- le **personnel** (administrateur, manager, receptionniste) qui utilise un back-office Windows ;
- les **clients** qui reservent en ligne via un site web.

Le projet doit egalement produire des bons de reservation PDF avec QR Code, envoyer des confirmations par e-mail, conserver des logs et permettre l'import/export des donnees.

## 2. Cahier des charges et objectifs

1. Construire une application .NET complete, maintenable et testable.
2. Separer les responsabilites avec une architecture en couches.
3. Utiliser Entity Framework Core avec SQL Server Express.
4. Fournir une authentification par roles.
5. Couvrir les operations CRUD, la recherche, le filtrage, le tri et la pagination.
6. Integrer PDF, QR Code, e-mail asynchrone, logs, Excel/CSV.
7. Livrer le code source, ce rapport et une presentation.

## 3. Conception - architecture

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

## 4. Conception - modele de donnees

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
- Gestion des comptes du personnel : creation, roles (Admin / Manager / Receptionniste), activation et desactivation.
- Recherche, filtrage, tri et pagination dans les listes.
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

## 11. Conformite au cahier des charges

| Exigence | Mise en oeuvre |
|---|---|
| Gestion des employes / utilisateurs | Ecran **Employes** (CRUD) + ecran **Utilisateurs** reserve aux administrateurs : creation de comptes, attribution des roles Admin/Manager/Receptionniste, activation/desactivation, liaison a un employe. |
| Gestion des clients | CRUD clients, recherche, tri, pagination. |
| Gestion des types de chambres, images, tarifs | CRUD types de chambres, chambres, images et tarifs saisonniers depuis le back-office. |
| Gestion de la disponibilite des chambres | Recherche de disponibilite par dates et nombre de personnes, controle des chevauchements, statut des chambres. |
| Gestion et suivi des reservations | Creation, confirmation, check-in, check-out, annulation, suppression, filtres par statut et periode, tri et pagination. |
| Gestion des paiements | Creation, marquer paye, remboursement, suppression, filtre par reservation, tri et pagination. |
| Alertes | Creation, lecture, marquage comme lu, suppression et alertes automatiques. |
| Exportation et importation Excel / CSV | Export/import des clients et des reservations aux formats Excel et CSV. |
| Generation du QR Code | QRCoder, QR affiche dans le back-office et telechargeable en PNG. |
| PDF du bon de reservation avec QR Code | QuestPDF, PDF telechargeable depuis le bureau et le web, QR Code integre. |
| Notification par email | MailKit/MimeKit, confirmation avec PDF joint ; serveur SMTP local de capture dans `logs/emails`. |
| Tableaux de bord | Indicateurs reservations, clients, chambres, revenus, dernieres reservations et alertes. |
| Creation de comptes clients | Inscription et connexion depuis le portail web. |
| Reservation client avec confirmation email | Parcours de recherche, reservation, controle de disponibilite, envoi de la confirmation avec PDF. |
| PDF du bon cote client | Telechargement depuis la page de details et depuis la liste des reservations. |
| Base de donnees | SQL Server Express, schema cree et alimente par `DbInitializer`. |
| ADO.NET ou Entity Framework | Entity Framework Core avec LINQ et Fluent API. |
| WPF pour le back-office | WPF MVVM avec CommunityToolkit.Mvvm. |
| ASP.NET Core MVC pour le front-office | ASP.NET Core MVC, vues Razor, HTML/CSS/JS vanilla. |
| Authentification | ASP.NET Core Identity, roles et comptes de demonstration. |
| Recherche, filtrage, tri, pagination | Services pagines et tries, listes filtrables cote back-office, recherche et pagination cote web. |
| Envoi d'email asynchrone | Envoi `async/await` avec MailKit, erreurs journalisees sans bloquer la reservation. |
| Fichiers logs | Serilog : `logs/web-*.log` et `logs/desktop-*.log`. |
| GitHub | Depot public : https://github.com/hghhasfkga/HotelReservations |

## 12. Mise en oeuvre

1. Restauration et compilation : `dotnet restore HotelReservation.slnx` puis `dotnet build HotelReservation.slnx`.
2. Demarrage du serveur SMTP local : `dotnet run --project tools/HotelReservation.SmtpDevServer -- logs/emails 2525`.
3. Demarrage du front-office : `dotnet run --project src/HotelReservation.Web --urls http://127.0.0.1:5032`.
4. Demarrage du back-office : `dotnet run --project src/HotelReservation.Desktop`.
5. Connexion avec les comptes de demonstration, creation d'une reservation, verification du PDF, du QR Code et du fichier `.eml`.
6. Verification finale : compilation sans avertissement ni erreur, parcours web et bureau testes.

## 13. Livrables

- **Projet** : solution `HotelReservation.slnx` complete (Domain, Application, Infrastructure, Web, Desktop, SmtpDevServer).
- **Rapport** : ce document (`docs/RAPPORT.md`).
- **Presentation** : `docs/Presentation.pptx` (generee par `docs/generate-presentation.ps1`).
- **Code source** : https://github.com/hghhasfkga/HotelReservations
- **Equipe** : groupe de 4 etudiants (completer avec les noms des membres avant le depot).
