# API Endpoints — TripAdvisorApp

This document lists the API endpoints and required authentication/roles. Use it for technical documentation and client integration.

> Notes:
>
> - `Authorize` without roles means any authenticated user.
> - When ownership checks are required, the controller/service enforces owner constraints (e.g., Host can only modify their own resources).
> - Route `POST /admin/register` is defined as an absolute route in `UsersController`.

---

## UsersController (`/api/users`)

| Method | Route | Auth / Roles | Description |
|---|---:|---|---|
| GET | `/api/users/verify` | AllowAnonymous | Verify user email (token in query) |
| POST | `/api/users/register` | AllowAnonymous | Register new user (Guest or Host) |
| POST | `/api/users/resend-verification` | AllowAnonymous | Resend email verification link |
| POST | `/api/users/login` | AllowAnonymous | Authenticate and obtain JWT |
| GET | `/api/users/{id}` | Authorize (authenticated) | Get user profile (owner or Admin can access others) |
| GET | `/api/users` | Authorize(Roles = Admin) | List all users (Admin only) |
| PUT | `/api/users/{id}` | Authorize (authenticated) | Update profile (owner or Admin) |
| DELETE | `/api/users/{id}` | Authorize(Roles = Admin) | Delete user (Admin only) |
| POST | `/admin/register` | Authorize(Roles = Admin) | Create an Admin user (absolute route defined in `UsersController`) |

---

## MediaController (`/api/media`)

| Method | Route | Auth / Roles | Description |
|---|---:|---|---|
| GET | `/api/media/for-bien/{bienId}` | Authorize | List media for a property (adds presigned GET URLs) |
| POST | `/api/media` | Authorize(Roles = Host,Admin) | Add a media item (Hosts/Admins) |
| POST | `/api/media/presigned-upload` | Authorize(Roles = Host,Admin) | Generate presigned PUT URL for direct upload to storage |
| DELETE | `/api/media/{mediumId}` | Authorize(Roles = Host,Admin) | Delete media (owner or Admin) |

---

## ReservationsController (`/api/reservations`)

| Method | Route | Auth / Roles | Description |
|---|---:|---|---|
| POST | `/api/reservations` | Authorize(Roles = Guest,Admin) | Create reservation (Guest) |
| GET | `/api/reservations/{reservationId}` | Authorize | Get reservation (guest, host of listing, or Admin) |
| GET | `/api/reservations/my-reservations` | Authorize(Roles = Guest,Admin) | Reservations made by authenticated Guest |
| GET | `/api/reservations/for-my-properties` | Authorize(Roles = Host,Admin) | Reservations for properties owned by Host |
| PUT | `/api/reservations/{reservationId}/status` | Authorize(Roles = Host,Admin) | Update reservation status (Host or Admin) |
| PUT | `/api/reservations/{reservationId}/cancel` | Authorize(Roles = Guest,Admin) | Cancel reservation (Guest) |
| DELETE | `/api/reservations/{reservationId}` | Authorize(Roles = Admin) | Delete reservation (Admin only) |

---

## AnnoncesController (`/api/annonces`)

| Method | Route | Auth / Roles | Description |
|---|---:|---|---|
| POST | `/api/annonces` | Authorize(Roles = Host,Admin) | Create listing (Annonce) |
| GET | `/api/annonces/{annonceId}` | Authorize | Get listing details |
| GET | `/api/annonces/my-listings` | Authorize(Roles = Host,Admin) | Listings owned by authenticated Host |
| GET | `/api/annonces/search` | Authorize | Search / filter listings |
| PUT | `/api/annonces/{annonceId}` | Authorize(Roles = Host,Admin) | Update listing (Host or Admin) |
| PUT | `/api/annonces/{annonceId}/cancel` | Authorize(Roles = Host,Admin) | Cancel listing (Host or Admin) |

---

## BiensController (`/api/biens`)

| Method | Route | Auth / Roles | Description |
|---|---:|---|---|
| POST | `/api/biens` | Authorize(Roles = Host,Admin) | Create a property (Bien) |
| GET | `/api/biens/{bienId}` | Authorize | Get property details |
| GET | `/api/biens/my-properties` | Authorize(Roles = Host,Admin) | Properties owned by authenticated Host |
| GET | `/api/biens` | Authorize | List all properties |
| PUT | `/api/biens/{bienId}` | Authorize(Roles = Host,Admin) | Update property (owner or Admin) |
| DELETE | `/api/biens/{bienId}` | Authorize(Roles = Host,Admin) | Delete property (owner or Admin) |
| POST | `/api/biens/{bienId}/media` | Authorize(Roles = Host,Admin) | Add media to a property (owner) |
| DELETE | `/api/biens/{bienId}/media/{mediumId}` | Authorize(Roles = Host,Admin) | Delete media from property (owner) |
| GET | `/api/biens/{bienId}/media` | Authorize | List media for a property |
