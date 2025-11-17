# TripAdvisorApp - Quick Start (local)

Ce document fournit une vue d'ensemble simple du projet, les endpoints critiques, deux flows d'exemple (avec commandes `curl`) et les commandes utiles pour lancer l'application en local.

## Résumé rapide

- But : backend API pour une application de location (gestion des Biens, Annonces, Réservations, Utilisateurs).
- Architecture : solution **.NET 9** en couches : `Api` (contrôleurs, DI/Injection de Dépendances), `Application` (logique métier), `Domain` (entités), `Infrastructure` (EF Core, repositories, intégrations).
- Intégrations courantes en dev : PostgreSQL, MailHog (SMTP dev), RabbitMQ (queue d'emails), MinIO (stockage d'objets), Redis (cache optionnel), Serilog (logs fichiers).

## Endpoints critiques (sélection)

- `POST /api/Users/register` — enregistrer un utilisateur (AllowAnonymous).
- `GET /api/Users/verify?token=...` — vérifier l'email (AllowAnonymous).
- `POST /api/Users/login` — authentifier et récupérer le JWT (AllowAnonymous).
- `POST /api/Biens` — créer un bien (Host).
- `POST /api/Annonces` — créer une annonce pour un bien (Host).
- `POST /api/Reservations` — créer une réservation (Guest).
- `GET /api/Reservations/my-reservations` — lister réservations du guest authentifié (Guest/Admin).
- `GET /api/Reservations/for-my-properties` — lister réservations pour les propriétés du host (Host/Admin).

> Remarque : beaucoup d'endpoints requièrent le header `Authorization: Bearer <token>`.


## Flow A — Inscription (Guest) → Vérification email → Connexion → Appel protégé

Les Rôles sont:

- Guest ou Invité qui veut réserver une chambre -> 1
- Host ou Hôte qui a des chambres à louer -> 2
- ADMIN qui gère la plateforme -> 3

1. Inscription :

Cet endpoint ne gère que la création d'un invité ou d'un hôte, alors dans `userRole` on ne pourra mettre que `1` ou `2`.

- Création d'un invité

```bash
curl -X POST http://localhost:5257/api/Users/register \
  -H "Content-Type: application/json" \
  -d '{"username":"doejohn","email":"doejohn20@gmail.com","password":"P@ssw0rd","firstName":"John","lastName":"DOE", "userRole": 1}'
```

- Création d'un hôte

```bash
curl -X POST http://localhost:5257/api/Users/register \
  -H "Content-Type: application/json" \
  -d '{"username":"aminacoly","email":"aminacoly20@gmail.com","password":"P@ssw0rd","firstName":"Amine","lastName":"COLY", "userRole": 2}'
```

2. Vérification d'email :

- Pour des besoins de tests, vous pouvez récupérer le `<TOKEN>` de vérification d'email depuis la base de données PostgreSQl avec :

```sh
psql -h localhost -U postgres -d TripAdvisorAppDb -c "SELECT \"IdUser\",\"Username\",\"Email\",\"EmailConfirmed\",\"EmailVerificationToken\" FROM \"Users\" WHERE \"Email\" = 'doejohn20@gmail.com';"
```

Astuce : Remplacez `doejohn20@gmail.com` par l'adresse email que vous avez utilisé récemment.

- Si vous avez le token (envoyé par email), appelez :

```bash
curl "http://localhost:5257/api/Users/verify?token=<TOKEN>"
```

3. Connexion pour récupérer le token JWT de session :

```bash
curl -X POST http://localhost:5257/api/Users/login \
  -H "Content-Type: application/json" \
  -d '{"usernameOrEmail":"doejohn","password":"P@ssw0rd"}'
```

Réponse : JSON contenant `user` et `token`.

4. Appel protégé (ex: mes réservations) — remplacer `<TOKEN>` :

```bash
curl -X GET http://localhost:5257/api/Reservations/my-reservations \
  -H "Authorization: Bearer <TOKEN>"
```

> Important : n'oubliez pas le préfixe `Bearer <TOKEN>` dans l'en-tête Authorization si vous utilisez **Swagger**.

## Flow B — Host: créer bien → créer annonce → voir réservations pour mes propriétés

1. Host se connecte (login) → récupère JWT.

```bash
curl -X POST http://localhost:5257/api/Users/login \
  -H "Content-Type: application/json" \
  -d '{"usernameOrEmail":"aminacoly","password":"P@ssw0rd"}'
```

2. Créer un bien (Host) :

```bash
curl -X POST http://localhost:5257/api/Biens \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <HOST_TOKEN>" \
  -d '{"libelleBien":"Appartement centre","descriptionBien":"...","region":"Paris","pays":"FR","nbreChambres":1,"maxGuests":2}'
```

3. Créer une annonce pour ce bien (Host) :

Les types de Bien sont:

- Apartment = 1,
- House = 2,
- Villa = 3,
- Studio = 4,
- Room = 5,
- Condo = 6,
- Cabin = 7

```bash
curl -X POST http://localhost:5257/api/Annonces \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer <HOST_TOKEN>" \
  -d '{
    "libelleBien": "Joli apt",
    "descriptionBien": "Un joli appartement 2 chambres avec douche intérieur + 1 Salon + 1 Cuisine, en plein centre ville.",
    "region":"Dakar",
    "pays":"Senegql",
    "address": "Rue 10, Medina, en face Le Tangana",
    "latitude": -17.1414342425,
    "latitude": 17.1414342425,
    "nbreChambres": 2,
    "nbreLits": 2,
    "nbreSalleEau": 2,
    typeBien: 1,
    "maxGuests":4
  }'
```

4. Voir réservations pour mes propriétés (Host) :

```bash
curl -X GET http://localhost:5257/api/Reservations/for-my-properties \
  -H "Authorization: Bearer <HOST_TOKEN>"
```

## Exécution locale — prérequis et commandes utiles

- Requis (dev) : .NET 9 SDK, Docker (optionnel pour services), Postgres, Redis (optionnel), RabbitMQ (optionnel), MailHog (optionnel), MinIO (optionnel).
- Pour lancer l'API :

```bash
dotnet restore
dotnet build
dotnet run --project TripAdvisorApp.Api/TripAdvisorApp.Api.csproj
```

`**Astuces**`: Testez l'API sur Swagger à l'URL `http://localhost:5257/swagger/index.html`

- Docker & Services dev utiles :

```bash
# Redis
docker run -d --name tripadvisor-redis -p 6379:6379 redis:7

# RabbitMQ (avec UI de management)
docker run -d --name tripadvisor-rabbit -p 5672:5672 -p 15672:15672 rabbitmq:3-management

# MailHog (SMTP dev + UI web)
docker run -d --name mailhog -p 1025:1025 -p 8025:8025 mailhog/mailhog

# Postgres (exemple)
docker run -d --name tripadvisor-postgres -p 5432:5432 -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=TripAdvisorAppDb postgres:15

# MinIO (optionnel)
docker run -d --name tripadvisor-minio -p 9000:9000 -e MINIO_ROOT_USER=minioadmin -e MINIO_ROOT_PASSWORD=minioadmin minio/minio server /data
```

## Debug rapide si un appel protégé renvoie 401

1. Vérifier l'en-tête Authorization : il doit être `Authorization: Bearer <TOKEN>` (avec l'espace après `Bearer`).
2. Vérifier que le token n'est pas expiré et contient les claims `nameid` (user id) et `role` (Guest/Host/Admin).
3. Si l'utilisateur vient d'être créé, vérifier que `EmailConfirmed` est `true` :

```bash
export PGPASSWORD=postgres
psql -h localhost -U postgres -d TripAdvisorAppDb -c "SELECT \"IdUser\",\"Username\",\"EmailConfirmed\",\"EmailVerificationToken\" FROM \"Users\" WHERE \"Email\"='doejohn20@gmail.com';"
```

4. Si besoin (dev seulement), marquer l'email comme confirmé dans la base :

```bash
psql -h localhost -U postgres -d TripAdvisorAppDb -c "UPDATE \"Users\" SET \"EmailConfirmed\" = true WHERE \"Email\" = 'doejohn20@gmail.com';"
```

## Où regarder dans le code

- Contrôleurs : `TripAdvisorApp.Api/Controllers` — points d'entrée HTTP.
- Logique métier : `TripAdvisorApp.Application/Services` (UserService, BienService, AnnonceService, ReservationService...).
- Référentiel / EF Core : `TripAdvisorApp.Infrastructure` (ApplicationDbContext, Repositories).
- Configuration (JWT, DB, Redis, Minio, RabbitMQ) : `TripAdvisorApp.Api/appsettings.json`.
