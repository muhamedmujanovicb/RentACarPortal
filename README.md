# FleetDrive — Rent-a-Car Web Platform
 
**Status:** completed (December 2026). Runs locally; not deployed.
 
FleetDrive is a web application for rent-a-car businesses. Companies manage their fleet, contracts and booking requests. Clients browse companies, send booking requests, follow them by email, and get vehicle recommendations for a planned trip.
 
I built it to learn ASP.NET Core and Entity Framework Core in depth. Everything listed here is implemented in the code and understood by me.
 
---
 
## Features 
 
**Company side**
- Dashboard of incoming booking requests: accept or decline with an optional reply
- Fleet manager and fleet overview (make, model and type from seeded lookup tables)
- Contract creator for walk-in rentals, and a contract history with Completed and Cancelled statuses
- Statistics (Chart.js): fleet utilization, revenue by vehicle type, most popular vehicles, average rental duration
 
**Client side**
- Partner companies and their available vehicles
- Booking requests with a server-calculated price and email updates
- **Vehicle recommender** (see below)
 
**Accounts**
- Client and company sign-up with email verification
- Cookie-based login and logout
- Password reset through a single-use emailed link
---
 
## Vehicle recommender 
A knowledge-based, context-aware recommender. The client picks a company and describes the trip and their preferences.
 
1. **Hard constraints** remove vehicles that can't work: not available, too few seats, no child safety when children travel, or a total trip cost over budget. Trip cost = fuel (using the diesel or petrol price for that car) + tolls + daily rate × days.
2. **Soft scoring** ranks the rest. For example, AWD/4WD gets points in snow, blizzard or off-road conditions, SUVs and minivans for elderly passengers, dual-zone AC and comfortable body types for long trips, plus matches with the client's preferences.
3. **Results** are sorted by score (the cheaper trip wins a tie), and each vehicle shows the reasons for its points.
 
The [recommender audit](RentACarPortal/recommender-audit.md) describes the first version and why it was rewritten.
---
 
## Technologies 🛠
- **Backend:** C#, ASP.NET Core 8 MVC, Entity Framework Core 8, cookie authentication, MailKit (SMTP)
- **Database:** SQLite, 8 code-first migrations with seed data
- **Frontend:** Razor views, Bootstrap 5, JavaScript, Chart.js
- **Tools:** Visual Studio Community, DB Browser for SQLite, Obsidian
---
 
## Structure 
```
RentACarPortal/
├── Controllers/   One controller per feature, protected by role
├── Services/      Business logic and queries (booking, dashboard, fleet,
│                  statistics, recommendations, email, passwords, tokens)
├── Models/        Entities, enums and status constants
├── Data/          AppDbContext and seed data
├── Migrations/    EF Core migrations
└── Views/         Razor views, one folder per controller
```
 
### Booking lifecycle
**Vehicle status**
```mermaid
stateDiagram-v2
    direction LR
    Available --> Pending: client sends a request (10-minute hold)
    Available --> Rented: company creates a contract directly
    Pending --> Rented: company accepts
    Pending --> Available: company declines / hold expires
    Rented --> Available: contract completed or cancelled
```
 
**Contract status**
```mermaid
stateDiagram-v2
    direction LR
    [*] --> Pending: client sends a booking request
    [*] --> Active: company creates a contract directly
    Pending --> Active: company accepts
    Pending --> Declined: company declines
    Pending --> Expired: hold expires
    Active --> Completed
    Active --> Cancelled
```
Every change is checked on the server against the current status. Declined and expired requests are kept as history, with the driver's personal details removed.
 
---
 
## Getting started 
Requirements: .NET 8 SDK, and a Gmail account with an App Password if you want emails to be sent.
 
```bash
git clone https://github.com/muhamedmujanovicb/RentACarPortal.git
cd RentACarPortal/RentACarPortal
 
dotnet dev-certs https --trust
 
dotnet user-secrets set "Email:Address" "your.address@gmail.com"
dotnet user-secrets set "Email:AppPassword" "your-app-password"
 
dotnet run --launch-profile https
```
The SQLite database is created and migrated on startup. Sign up as a company to add vehicles, and as a client to book them and try the recommender.
 
---
 
## Concepts applied 
- **Architecture:** MVC monolith, service layer, dependency injection and lifetimes (avoiding captive dependencies), interfaces (`IEmailSender`), immutable records, code-first migrations, seed data
- **Authentication and authorization:** cookie authentication with claims, middleware order, a database re-check of the cookie on every request, role-based authorization, ownership checks against IDOR, 404 instead of 403 for other users' records
- **Security:** salted PBKDF2 password hashing, SHA-256 for random tokens, cryptographic random numbers, CSRF protection with a global anti-forgery filter, over-posting protection with `[Bind]`, HTML-encoded email content, email links built from a configured address (against Host header injection), user enumeration defenses, hardened cookies (HttpOnly, Secure, SameSite Lax, absolute 8-hour expiry)
- **Concurrency:** race conditions and lost updates reproduced, then prevented with optimistic concurrency (a GUID concurrency token). Related changes are saved together or not at all, and sign-up uses an explicit transaction
- **Data validity:** enums and named constants instead of magic strings, valid state transitions, server-side price calculation, unique indexes, data minimization
- **Queries:** eager loading (`Include`/`ThenInclude`), LINQ grouping, joins and aggregation
- **Email:** SMTP over TLS with MailKit, verification and password reset with single-use, expiring tokens
---
 
## Known limitations 
- **Security:** a [security review](docs/security-review.md) was done in November 2026. The email links, password rules, crashes and broken links it found are fixed. The rest is left open because the app is not deployed. The main ones: no rate limiting or login lockout, sessions that survive a password reset, sign-up revealing registered emails, and response times that can reveal whether an account exists. The public git history contains an old test database (test data only).
- **Bookings:** a request is held for 10 minutes, and expiry is processed only when the company opens its dashboard. Vehicles have a current status, not a calendar, so a contract with a future start date blocks the vehicle right away.
- **Recommender:** checks a vehicle's current status, not availability on specific dates, and does not use booking history.
