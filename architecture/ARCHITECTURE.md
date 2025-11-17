# Architecture du backend - TripAdvisorApp

Ce document décrit l'architecture proposée pour le backend existant (projets : `TripAdvisorApp.Api`, `TripAdvisorApp.Application`, `TripAdvisorApp.Domain`, `TripAdvisorApp.Infrastructure`). Les diagrammes de contexte et des cas d'utilisation sont fournis dans `architecture/diagrams/` au format PlantUML.

## Résumé de l'architecture

- Style : architecture hexagonale / Onion (Domain-centric)
- Couches principales :
  - `Api` : couche d'entrée HTTP (Controllers, validation, mapping DTOs)
  - `Application` : logique d'application, services, DTOs, mapping (AutoMapper)
  - `Domain` : entités métier, énumérations, interfaces de repository et unit-of-work
  - `Infrastructure` : implémentations concrètes des repositories, EF Core `ApplicationDbContext`, migrations

## Carte des composants (mapping dossier -> responsabilité)

- `TripAdvisorApp.Api`
  - `Controllers/*` : points d'entrée REST (Annonces, Biens, Media, Reservations, Users)
  - `Program.cs` : démarrage, DI registration, Middlewares
  - Configuration : `appsettings.json`, `appsettings.Development.json`

- `TripAdvisorApp.Application`
  - `Services/*` : orchestration des opérations métiers, règles applicatives
  - `DTOs/*` : modèles d'entrée/sortie exposés par l'API
  - `MappingProfiles` : mappings entre entités et DTOs

- `TripAdvisorApp.Domain`
  - `Entities/*` : classes métier (`Annonce`, `Bien`, `Medium`, `Reservation`, `User`)
  - `Enums/*` : énumérations (statuts, types)
  - `Interfaces/*` : contrats pour repositories et unit-of-work

- `TripAdvisorApp.Infrastructure`
  - `Data/ApplicationDbContext.cs` : EF Core DbContext + configurations
  - `Repositories/*` : implémentations concrètes de `IGenericRepository`, `IAnnonceRepository`, etc.
  - `UnitOfWork.cs` : orchestration des repositories et transaction

## Infra & services externes (effectifs)

Le projet utilise (ou est prévu pour utiliser) les services infra suivants :

- **Postgres** : base de données relationnelle principale (EF Core).
- **MinIO** : stockage d'objets S3-compatible pour les médias (uploads/downloads depuis l'API).
- **Redis** : cache distribué (utilisé via `IDistributedCache` dans la couche `Application`; le client bas-niveau `IConnectionMultiplexer` est enregistré uniquement dans `Api`).
- **RabbitMQ** : broker de messages pour traitements asynchrones (envoi d'e-mails, tâches lourdes, génération d'images/vignettes).
- **MailHog / SMTP (dev)** : capture des e-mails en développement. Les workers consomment les messages RabbitMQ et envoient via SMTP.
- **Twilio** : service SMS (optionnel, appelé par les workers pour notifications SMS).
- **Serilog** : logging structuré vers fichiers locaux (et adaptable vers sinks centralisés).

Ces services sont renseignés dans la documentation `QUICKSTART.md` et dans les diagrammes PlantUML sous `architecture/diagrams/`.

## Principes et décisions d'architecture

- Séparation claire des responsabilités : la couche `Application` contient la logique d'orchestration, la couche `Domain` contient le modèle métier pur.
- Repositories & UnitOfWork exposent des interfaces dans `Domain` pour faciliter le test et le remplacement d'implémentations.
- Controllers restent fins : validation d'entrée + appel aux services d'Application.
- Mapping automatique (existant via `MappingProfile`) pour transformer entités <-> DTOs.
- EF Core gère la persistance en Infrastructure ; migration files déjà présentes.

- Caching : la stratégie de caching appliquée est du cache-aside via `IDistributedCache` (JSON encodé en UTF-8). Pour limiter l'usage d'opérations spécifiques à Redis (comme les suppressions par pattern), les caches de listes/recherches utilisent des clés versionnées (ex. `annonces:search:version`) qui sont incrémentées lors d'écritures/updates afin d'invalider en masse côté lecture sans exposer la couche `Application` au client Redis bas-niveau.
- Séparation des responsabilités Redis : la couche `Application` **n'utilise pas** `StackExchange.Redis` ni `IConnectionMultiplexer` — elle dépend uniquement de `IDistributedCache`. Le client StackExchange est enregistré dans `TripAdvisorApp.Api` (si nécessaire pour des opérations spécifiques dans le middleware ou controllers).

## Sécurité et Auth

- Authentication/Authorization : si JWT/Identity n'est pas déjà présent, prévoir l'ajout dans `Api/Program.cs`.
- Les DTOs d'authentification existent déjà (`LoginDto`, `AuthResponseDto`) — intégrer un service d'authentification dans `Application` si nécessaire.

- Flux d'inscription / vérification : le système exige la confirmation d'email avant d'autoriser le login avec rôle normal. En dev, MailHog capture l'email ; la vérification peut aussi être simulée en mettant à jour le flag `EmailConfirmed` via la base.

## Flux de requête (exemple : création d'une annonce)

1. Client envoie POST `/api/annonces` avec `CreateAnnonceDto`.
2. Controller `AnnoncesController` reçoit la requête et valide DTO.
3. Controller appelle `IAnnonceService.CreateAnnonce(dto)` dans `Application`.
4. Service mappe DTO -> Entité (`Annonce`) via AutoMapper.
5. Service appelle `IUnitOfWork.AnnonceRepository.Add(annonce)` et `IUnitOfWork.Commit()`.
6. Infrastructure (EF Core) persiste l'entité.
7. Service retourne `AnnonceDto` au controller, qui renvoie la réponse HTTP.

## Contraintes non-fonctionnelles

- Scalabilité : API stateless, peut être mise derrière un load balancer.
- Observabilité : ajouter logging (serilog) et métriques (Prometheus/OpenTelemetry).
- Tests : services et repositories doivent être couverts par tests unitaires et d'intégration (in-memory DB ou SQLite).

## Diagrammes

- `architecture/diagrams/context.puml` : diagramme de contexte système
- `architecture/diagrams/usecases.puml` : diagramme des cas d'utilisation

- `architecture/diagrams/usecases.puml` a été mis à jour pour refléter les services infra (Redis, RabbitMQ, MinIO, MailHog/Twilio, Serilog, workers) — voir commit récent.
- Recommandation PlantUML : nommer les diagrammes `@startuml <name>` pour une meilleure lisibilité et pour faciliter les rendus automatisés.

Voir `architecture/diagrams/README.md` pour les instructions de rendu.

## Étapes recommandées suivantes

- Ajouter un diagramme de séquence pour les cas critiques (réservation, upload média).
- Documenter les points d'extension (ex. stratégie de stockage médias — local vs S3).
- Ajouter une page ``DEPLOYMENT.md`` avec pipeline CI/CD et variables d'environnement.

- Documenter la procédure de déploiement/infra : fichiers `docker-compose` (Postgres, Redis, RabbitMQ, MinIO, MailHog) et secrets à fournir en CI.
- Ajouter des tests d'intégration qui démarrent une stack de test (containers) pour valider :
  - le flow d'inscription / vérification (MailHog);
  - la mise en cache et invalidation (Redis);
  - la consommation des jobs via RabbitMQ (workers).

---

Fichier mis à jour automatiquement pour refléter l'architecture effective (services intégrés et décisions récentes concernant le caching et la séparation des responsabilités Redis). Si tu veux, j'applique aussi les corrections de style Markdown (espaces / numérotation) et j'ajoute une courte section `Run locally` avec la commande recommandée `docker compose -f docker-compose.dev.yml up`.
