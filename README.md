# Yummy-Yey — Premium Catering Platform

A full-stack catering marketplace built with ASP.NET Core 10.0 MVC as part of the CENG382 (2025–2026) lab course. Users browse caterers on an interactive split-panel map, add items to a session-backed cart, and check out with PDF receipts. Caterers manage their own menus, orders, and analytics dashboard. Admins oversee the entire platform through a dedicated management suite.

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 10.0 MVC |
| ORM | Entity Framework Core 10.0 |
| Database | SQL Server (LocalDB for development) |
| Auth | ASP.NET Core Identity + Email 2FA |
| Real-time | SignalR (order-level live chat) |
| PDF Generation | QuestPDF (receipts & agreements) |
| Email | SMTP via Gmail (2FA codes + order notifications) |
| Caching | `IMemoryCache` (distance results, 5-minute TTL) |
| Frontend | Razor Views, Tailwind CSS (Play CDN) |
| Design System | Editorial newspaper style — black/cream monochromatic palette |
| Typography | Playfair Display (headlines) · Source Serif 4 (body) · Libre Baskerville (labels) |
| Icons | Material Symbols Outlined |
| Maps | Google Maps JavaScript API (browse map) + Distance Matrix API (batched, server-side) |
| Session | Server-side session (60-minute idle timeout) |

---

## Prerequisites

- .NET 10 SDK
- SQL Server LocalDB (ships with Visual Studio) or a full SQL Server instance
- Visual Studio 2022+ or VS Code with the C# Dev Kit
- A Google Maps API key (server key for Distance Matrix; browser key for JS map)
- A Gmail account with App Password for SMTP email

---

## Getting Started

1. Clone the repo and navigate into the project folder:
   ```bash
   git clone <repo-url>
   cd Ceng382_25-26_202211080/CateringApp
   ```

2. Update `appsettings.json` with your credentials:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=CateringAppDb;Trusted_Connection=True;MultipleActiveResultSets=true"
   },
   "GoogleMaps": {
     "ServerApiKey": "YOUR_SERVER_KEY",
     "BrowserApiKey": "YOUR_BROWSER_KEY"
   },
   "Email": {
     "SmtpHost": "smtp.gmail.com",
     "SmtpPort": 587,
     "SenderEmail": "you@gmail.com",
     "SenderPassword": "YOUR_APP_PASSWORD",
     "SenderName": "Yummy-Yey"
   }
   ```

3. Apply database migrations:
   ```bash
   dotnet ef database update
   ```

4. Run the app:
   ```bash
   dotnet run
   ```

Roles (`Admin`, `Caterer`, `User`) and seed data are created automatically on first startup.

---

## Project Structure

```
Ceng382_25-26_202211080/
├── CateringApp/
│   ├── Controllers/
│   ├── Data/
│   ├── Hubs/                     # SignalR hub (OrderChatHub)
│   ├── Migrations/
│   ├── Models/
│   │   ├── Entities/
│   │   ├── Settings/             # Strongly-typed config (GoogleMapsSettings)
│   │   └── ViewModels/
│   ├── Services/
│   ├── Views/
│   ├── wwwroot/
│   │   └── uploads/menu/         # User-uploaded menu item images
│   ├── appsettings.json
│   ├── CateringApp.csproj
│   └── Program.cs
├── security_audit_report.txt
└── README.md
```

---

## Controllers

| File | Role | Key Actions |
|---|---|---|
| `HomeController.cs` | Public landing page, browse & caterer detail | `Index`, `Browse`, `CatererPage`, `Privacy` |
| `AccountController.cs` | Auth flows with email 2FA | `Register`, `Login`, `VerifyCode`, `ResendCode`, `Logout`, `AccessDenied` |
| `CatererController.cs` | Caterer dashboard, menu, orders, ratings | `Setup`, `Dashboard`, `Menu`, `CreateMenuItem`, `EditMenuItem`, `DeleteMenuItem`, `UpdateOrderStatus`, `Orders`, `Ratings` |
| `CartController.cs` | Shopping cart | `Index`, `Add`, `Remove`, `UpdateQuantity` |
| `PaymentController.cs` | Checkout, PDF generation, order confirmation | `Index`, `Process`, `Agreement`, `Receipt` |
| `AdminController.cs` | Platform administration | `Index`, `Users`, `Caterers`, `ApproveCaterer`, `RevokeCaterer`, `Orders`, `Logs` |
| `RatingController.cs` | Review submission | `Submit` |

---

## Models

### Entities (`Models/Entities/`)

| File | Description |
|---|---|
| `ApplicationUser.cs` | Extends `IdentityUser` — adds `FullName`, `Address`, geo-coordinates (`Latitude`, `Longitude`), `IsActive`, `CreatedAt`, and nav-props to `Order` and `Rating`. |
| `Caterer.cs` | A caterer profile linked to an `ApplicationUser`. Holds business name, description, category, geo-coordinates, `IsApproved`, and nav-props to `MenuItem` and `Rating`. |
| `MenuItem.cs` | A dish offered by a caterer. Has `BasePrice`, `ImageUrl`, availability flag, and links to `CustomizationGroup`, `OrderItem`, and `Rating`. |
| `CustomizationGroup.cs` | A named group of options for a menu item (e.g., "Size", "Toppings"). Supports single-select and multi-select. |
| `CustomizationOption.cs` | An individual option within a group, with a `PriceModifier` and `IsRemovable` flag. |
| `Order.cs` + `OrderItem.cs` | An order placed by a user. `OrderStatus` enum: `Pending → Confirmed → Preparing → Delivered / Cancelled`. `OrderItem` stores quantity, unit price, and selected customization options as a JSON string. |
| `Rating.cs` | A review tied to a specific order. `MenuItemId == null` = caterer-level review; `MenuItemId` set = per-item review. A composite unique index prevents duplicates. |
| `Log.cs` | Application-level audit/activity log — `Action`, `Details`, `Level` (Info / Warning / Error), `UserId`, `IpAddress`, `CreatedAt`. |
| `ChatMessage.cs` | A real-time chat message scoped to an order, exchanged between the customer and the caterer via SignalR. |

### ViewModels (`Models/ViewModels/`)

| File | Purpose |
|---|---|
| `AccountViewModels.cs` | `LoginViewModel`, `RegisterViewModel`, `VerifyCodeViewModel` — form data for auth pages and 2FA verification. |
| `CartViewModels.cs` | `CartViewModel`, `AddToCartViewModel` — cart display and add-to-cart form with customization options. |
| `CatererViewModels.cs` | `CatererSetupViewModel`, `MenuItemCreateViewModel` (includes `IFormFile? Image`), `MenuItemEditViewModel`. |
| `HomeViewModels.cs` | `HomeIndexViewModel`, `HomeBrowseViewModel`, `CatererPageViewModel`, `CatererWithDistance`, `TopRatedDishViewModel`. |
| `PaymentViewModels.cs` | `PaymentViewModel` — checkout form data, distance warning, and receipt display. |

### Settings (`Models/Settings/`)

| File | Purpose |
|---|---|
| `GoogleMapsSettings.cs` | Strongly-typed binding for `appsettings.json → GoogleMaps` (`ServerApiKey` + `BrowserApiKey`). |

---

## Data Layer (`Data/`)

| File | Purpose |
|---|---|
| `AppDbContext.cs` | EF Core context inheriting `IdentityDbContext<ApplicationUser>`. Registers all `DbSet`s and configures decimal precision, unique indexes, and cascade-delete rules. |
| `RoleSeeder.cs` | Ensures `Admin`, `Caterer`, and `User` roles exist at startup. |
| `DataSeeder.cs` | Seeds sample caterers, menu items, orders, and ratings on first run. |

### DbSets

`Caterers`, `MenuItems`, `CustomizationGroups`, `CustomizationOptions`, `Orders`, `OrderItems`, `Ratings`, `Logs`, `ChatMessages` — plus the Identity tables managed by `IdentityDbContext`.

---

## Services (`Services/`)

| File | Responsibility |
|---|---|
| `CartService.cs` | Session-backed shopping cart: add, remove, update quantity, and clear items. |
| `LogService.cs` | Writes structured log entries (`Info` / `Warning` / `Error`) to the `Logs` table. |
| `EmailService.cs` | Sends transactional emails via SMTP: 2FA codes (login and registration) and HTML order confirmation emails. |
| `GoogleMapsService.cs` | **Batched** Distance Matrix API: collects all caterer destinations, fires a single HTTP request, parses `rows[0].elements[i]`, and caches each pair individually in `IMemoryCache` for 5 minutes. Also provides `GeocodeAsync` for address → coordinates. |
| `PdfService.cs` | Generates PDF receipts and payment agreements using QuestPDF. |

All services are registered as `Scoped` in `Program.cs` (except `IMemoryCache` which is `Singleton`).

---

## Hubs (`Hubs/`)

| File | Responsibility |
|---|---|
| `OrderChatHub.cs` | SignalR hub mounted at `/hubs/orderChat`. Scopes messages to an order room; both the customer and the assigned caterer can send and receive messages in real time. |

---

## Views

```
Views/
├── Account/
│   ├── Login.cshtml          — Standalone login page
│   ├── Register.cshtml       — Standalone registration page
│   ├── VerifyCode.cshtml     — 2FA code entry (shared by login and register flows)
│   └── AccessDenied.cshtml   — Shown on 403
├── Admin/
│   ├── Index.cshtml          — Dashboard: system stats (users, orders, revenue, caterers), map, caterer table
│   ├── Users.cshtml          — User list with role badges and search
│   ├── Caterers.cshtml       — Caterer list with approve/revoke actions and filters
│   ├── Orders.cshtml         — All orders with status filter and search
│   └── Logs.cshtml           — Paginated activity logs with level/action/search filters
├── Cart/
│   ├── Index.cshtml          — Cart contents, totals, and checkout link
│   └── Add.cshtml            — Add-to-cart form with customization options
├── Caterer/
│   ├── Setup.cshtml          — First-time caterer onboarding
│   ├── Dashboard.cshtml      — Stats (menu items, orders, revenue, avg rating), map, recent items
│   ├── Menu.cshtml           — Menu item table
│   ├── CreateMenuItem.cshtml — New menu item form (with image upload)
│   ├── EditMenuItem.cshtml   — Edit menu item form (with image preview + replace)
│   ├── Orders.cshtml         — Incoming orders with status update controls
│   └── Ratings.cshtml        — Customer reviews received
├── Home/
│   ├── Index.cshtml          — Landing page: hero search, category pills, restaurant grid
│   │                           (6 cards + Load More), top-rated dishes scroll, partner CTA
│   ├── Browse.cshtml         — Split-panel browse: 40% scrollable caterer list +
│   │                           60% sticky Google Maps with markers, click-to-focus sync
│   ├── CatererPage.cshtml    — Public caterer detail: menu grid, ratings, stats
│   └── Privacy.cshtml        — Privacy policy
├── Order/
│   └── MyOrders.cshtml       — Customer order history with inline rating form (delivered orders)
├── Payment/
│   ├── Index.cshtml          — Checkout form with distance/delivery warning
│   ├── Agreement.cshtml      — Terms & payment agreement (PDF download)
│   └── Receipt.cshtml        — Order confirmation receipt (PDF download)
└── Shared/
    ├── _Layout.cshtml                    — Master layout
    ├── _ValidationScriptsPartial.cshtml  — jQuery Validation scripts
    └── Error.cshtml                      — Generic error page
```

---

## Design System

The UI uses a **light-mode editorial newspaper** aesthetic. All styling is via inline styles and a thin CSS class layer — no separate design framework is required.

### Palette

| Token | Value | Usage |
|---|---|---|
| Ink Black | `#0a0a0a` / `#1a1a1a` | Primary text, borders, buttons, navbars |
| Warm Cream | `#f8f6f1` | Page and card background |
| Stone | `#f0ede6` | Hover states, section backgrounds |
| Mid Gray | `#c8c8c8` | Borders, placeholders, secondary text |
| Muted | `#6a6a6a` / `#3a3a3a` | Supporting text |

### Typography

| Role | Font |
|---|---|
| Display / Section headings | Playfair Display (serif) |
| Subheadings / Card titles | Playfair Display |
| Body / Descriptions | Source Serif 4 (serif, italic for supporting text) |
| Labels / Caps / Badges | Libre Baskerville (700, letterspaced, uppercase) |

---

## Key Features

### Authentication
- Email + password login with **email 2FA** on both Register and Login flows
- Cryptographically random 6-digit code, valid 10 minutes, max 3 attempts, 60-second resend cooldown
- 2FA state (including registration details) stored server-side in session — never exposed to the client
- Login success, login failure (with IP), and registration are all written to the `Logs` table

### Browse & Map
- **Home page**: category-pill filtering (client-side, no reload), 6-card grid with "Load More" JS pagination
- **Browse page**: 40/60 split layout — scrollable caterer list on the left, sticky Google Maps panel on the right
- Clicking a card pans the map to the marker and opens an info window; clicking a marker highlights and scrolls to the card
- "Share Location" button → browser geolocation → page reload with `?lat&lng` → results sorted by distance
- Distance results are **batched** (one API call for all caterers) and cached in `IMemoryCache` for 5 minutes keyed on coordinates rounded to 3 decimal places
- Search filters by **name or category only**, sorted by distance (with location) or alphabetically (without)

### Caterer Management
- Caterers complete a setup form; address is geocoded via the Geocoding API to store lat/lng
- Dashboard shows menu item stats, total orders, delivered orders, total revenue, and average rating
- Menu items support image uploads (stored in `wwwroot/uploads/menu/`)
- Caterers update order status (`Pending → Confirmed → Preparing → Delivered / Cancelled`)

### Orders & Payments
- Session-backed cart with customization option support
- Payment flow: checkout form → agreement page (PDF) → confirmation receipt (PDF)
- Distance warning shown at checkout if caterer is far from user

### Ratings
- Only available for `Delivered` orders the user placed
- Supports both caterer-level reviews (`MenuItemId == null`) and per-item reviews
- Average ratings displayed on caterer pages, browse cards, and caterer dashboard

### Live Chat
- Real-time order-scoped chat between the customer and caterer via SignalR (`/hubs/orderChat`)

### Admin Panel
- System stats: registered users, total orders, total revenue, delivered orders, caterer counts
- Full CRUD-style management: approve/revoke caterers, view all users with roles, browse all orders by status
- Paginated activity log (50 entries/page) with level, action, and detail filters

---

## Configuration

### `appsettings.json`
- **DefaultConnection** — SQL Server connection string.
- **GoogleMaps.ServerApiKey** — Server-side key for Distance Matrix and Geocoding API calls.
- **GoogleMaps.BrowserApiKey** — Client-side key for the Maps JavaScript API.
- **Email.*** — SMTP settings for Gmail (host, port, sender address, app password).

### `Program.cs` — Service Registrations
```
AddDbContext → AddIdentity → AddMemoryCache → AddSession → AddHttpClient("GoogleMaps")
→ AddScoped<CartService, LogService, EmailService, GoogleMapsService, PdfService>
→ AddSignalR → AddControllersWithViews
```

### `Program.cs` — Middleware Pipeline Order
```
HTTPS Redirection → Static Files → Routing → Session → Authentication → Authorization → MVC Routes → SignalR Hub
```

Password policy: minimum 8 characters, at least one digit, uppercase not required, email confirmation not required.

---

## Roles & Authorization

| Role | Access |
|---|---|
| `User` | Browse caterers, manage cart, place and track orders, submit ratings, use live chat. |
| `Caterer` | All User access + caterer setup, dashboard, menu management, order status updates, view own ratings. |
| `Admin` | Full platform access — admin dashboard, user/caterer/order management, activity logs. |

Role seeding happens automatically at startup via `RoleSeeder.SeedRolesAsync`.

---

## Database Schema Overview

```
ApplicationUser ──< Order ──< OrderItem >── MenuItem >── CustomizationGroup ──< CustomizationOption
      │               │                         │
      │               └──< Rating               └── ImageUrl (file in wwwroot/uploads/menu/)
      │               └──< ChatMessage
      └──< Rating
Caterer ──< MenuItem
        ──< Rating
        ──< Order
```

Key constraints:
- `Rating` has a composite unique index on `(UserId, OrderId, MenuItemId, CatererId)`.
- `OrderItem → Order` and `OrderItem → MenuItem` both use `Restrict` on delete.
- `Rating → Caterer` and `Rating → MenuItem` use `NoAction` to avoid cascade cycles.

---

## Security

A full security audit was conducted on 2026-05-09. Findings are in `security_audit_report.txt`. Implemented protections:

- **CSRF protection** — anti-forgery tokens on all POST forms.
- **Identity-managed password hashing** — no plain-text passwords stored.
- **Email 2FA on both Login and Register** — see Authentication section above.
- **Role-based authorization** on all sensitive routes (`[Authorize(Roles = "...")]`).
- **Audit logging** — login success, login failure (with IP), registration, caterer approvals/revocations all written to the `Logs` table.
- **Input validation** at both client (jQuery Validation) and server level.
- Payment processing is a simulation — no real card data is stored or transmitted.
