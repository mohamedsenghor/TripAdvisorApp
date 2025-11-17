# Diagramme de contexte — TripAdvisorApp (FR)

Objectif : fournir un schéma de contexte global décrivant les composants qui interagissent pour faire fonctionner l'application, leurs responsabilités, protocoles d'échange et points d'intégration externes.

## Vue d'ensemble (haut niveau)

- Client (Web SPA / Mobile) : interface utilisateur. Communique en HTTPS (REST/JSON) avec l'API pour toutes les actions métier.
- Reverse Proxy / Load Balancer : point d'entrée (ex. Nginx) — TLS termination, routage vers instances API.
- API (TripAdvisorApp.Api) : serveur ASP.NET Core exposant les endpoints REST. Gère authentification (JWT), autorisation (rôles), validation, orchestration des services applicatifs.
- Services Applicatifs & Domaine : implémentations de la logique métier, règles de sécurité, mapping DTO/Entity.
- Base de données (PostgreSQL) : stockage persistant des entités (users, biens, annonces, reservations, media metadata).
- Stockage d'objets (MinIO) : stockage des médias (images, vidéos). Le client peut uploader directement via des URL signées (presigned PUT).
- Broker de messages (RabbitMQ) : file de messages asynchrones pour fiabiliser tâches (envoi d'emails, notifications, jobs longue durée).
- Workers / Consumers (HostedService) : consommateurs de messages (hosted background services) qui traitent les jobs (envoi email via SMTP, envoi SMS, tasks de maintenance), avec logique de retry / DLQ.
- Serveur SMTP (MailHog self-hosted en dev/proto) : instance SMTP locale (MailHog) utilisée pour intercepter les emails envoyés par les workers via MailKit pendant le développement.
- Cache (Redis) : cache distribué en mémoire pour accélérer les lectures fréquentes (listings, résultats de recherche, sessions courtes, compteurs de rate-limit). Utiliser Redis (standalone ou managed) avec TTL et invalidation coordonnée.
- Fournisseur SMS : `Twilio` (API HTTPS) pour l'envoi de SMS de vérification.
- Logs : application utilise `Serilog` et écrit les logs structurés dans un fichier local (ex. `app.log`).

## Flux principaux (séquences)

1. Authentification / Auth
   - L'utilisateur se logge via `POST /api/users/login`.
   - L'API valide les identifiants (BDD) puis renvoie un JWT signé.
   - Le client inclut `Authorization: Bearer <token>` sur les requêtes suivantes.

2. Inscription & Vérification d'email
   - Client `POST /api/users/register` → API crée user dans Postgres (EmailConfirmed=false), génère token de vérification en base.
   - API publie un message `EmailVerification` sur RabbitMQ.
   - Worker consume le message, envoie l'email via SMTP.
   - L'utilisateur clique sur `/api/users/verify?token=...` → API valide token et met `EmailConfirmed=true`.

3. Upload de médias (flow presigned)
   - Client demande `POST /api/media/presigned-upload` à l'API.
   - L'API génère une URL présignée (MinIO S3 API) et la retourne.
   - Le client upload directement sur MinIO via la URL présignée (HTTPS PUT).
   - Après upload, client appelle `POST /api/media` ou `POST /api/biens/{id}/media` pour enregistrer le metadata (objectName) en DB.

4. Réservation
   - Guest `POST /api/reservations` → API valide disponibilité (Domain + DB), crée reservation en Postgres.
   - API publie événements si nécessaire (ex: notification au host), via RabbitMQ.
   - Worker envoie email/SMS au host.

## Protocoles et points d'intégration

- HTTPS (REST/JSON) : UI ↔ API (authentification via JWT en header).
- SQL (PostgreSQL) : API/Services ↔ BDD via EF Core.
- S3-compatible (MinIO) : API ↔ MinIO (création de presigned URLs), Client ↔ MinIO (upload direct via presigned URL).
- AMQP (RabbitMQ) : AppService publie jobs, Workers consomment.
- SMTP : Worker → Provider SMTP (envoi d'e-mails via MailKit).
- HTTPs API (Twilio) : Worker → fournisseur SMS (vérification téléphone).
- Redis : API/Services/Workers ↔ Redis via client (StackExchange.Redis) pour cache GET/SET, counters, locks (SETNX / RedLock).

## Résilience & Observabilité

- Message broker (RabbitMQ) assure persistance des jobs, possibilité de DLX (dead-letter exchange) pour erreurs persistantes.
- Workers doivent implémenter : idempotence, retry backoff, enregistrement d'état en BDD/log.
- Monitoring : exposer métriques (durée des requêtes, erreurs 5xx, message rates), traces distribuées si nécessaire.
- Logs structurés : l'application utilise `Serilog` et écrit dans un fichier local (ex. `logs/app.log`) ; vous pouvez ajouter un forwarder plus tard si besoin.

## Caching (Redis) — recommandations et usages

- Objectifs : réduire latence et charge DB pour lectures fréquentes (listings, résultats de recherche, pages publiques), stocker compteurs (rate limiting) et verrous distribués (reservation flow coordination).
- Bibliothèque recommandée : `StackExchange.Redis` (client .NET performant).
- Patterns d'usage :
  - Cache-aside (read-through): lire dans Redis, si absent charger depuis Postgres et écrire en cache avec TTL.
  - Write-through / invalidation : après modification d'une entité, invalider la clé liée ou mettre à jour le cache.
  - Short TTL pour données hautement volatiles (ex. disponibilité pour réservation) ; plus long TTL pour pages et recherches.
  - Utiliser une clé de version (schema version) ou pattern `prefix:resource:{id}` pour faciliter invalidation.
  - Pour opérations critiques (réservation) utiliser des verrous Redis (SET with NX + TTL) ou RedLock pour coordonner les workers/instances.

- Surveillance : monitorer hit ratio, memory usage, evictions, latency.

## Déploiement & operational

- Redis : en dev, lancer via `docker-compose` (image `redis:7-alpine`) ; en prod, privilégier service managé (AWS Elasticache, Azure Cache for Redis) ou cluster Redis en HA.
- Configuration : stocker endpoint Redis et credentials dans les secrets d'environnement et utiliser une connexion avec `abortConnect=false` et retry policy.
- Sécurité : activer AUTH, configurer VPC/private network et TLS si exposé.

## Sécurité et bonnes pratiques

- Forcer TLS sur toutes les communications publiques.
- Stocker secrets (connection strings, credentials SMTP, clés MinIO, RabbitMQ) dans un vault (HashiCorp Vault, Azure Key Vault) ou secrets manager.
- Limiter la durée des présigned URLs (ex. 5–15 minutes) et vérifier le Content-Type attendu côté MinIO et metadata.
- JWT : court TTL pour access token + refresh token si nécessaire.
- Rate limit sur endpoints sensibles (login, resend-verification).
- Validation stricte des inputs côté API et sanitation des objets uploadés.

## Déploiement (recommandation rapide)

- Environnements : `dev` (docker-compose), `staging`, `prod`.
- Orchestration : Kubernetes (GKE/EKS/AKS) ou Docker Swarm ; services critiques (RabbitMQ, PostgreSQL, MinIO) en HA ou services managés.
- CI/CD : Pas encore en place dans le dépôt. En dev on utilise `docker-compose` pour lancer les dépendances (Postgres, MinIO, RabbitMQ, MailHog). Prévoir pipeline (GitHub Actions) pour automatiser build/tests/deploiement plus tard.
- Stockage d'objets : en prod, envisager un objet store managé (S3) ou MinIO en cluster.
