# GearVault — ASP.NET Core Identity + InMemory DB Demo

An ASP.NET Core 9 MVC application that demonstrates **ASP.NET Core Identity** backed by an **EF Core InMemory** database, with role-based, policy-based, and claims-based authorization.

---

## Project Structure

```
IdentityAuthDemo/
├── IdentityAuthDemo.csproj        # .NET 9 Web SDK + Identity + EF InMemory packages
├── Program.cs                     # Services, Identity config, policies, seed logic, pipeline
├── README.md
│
├── Data/
│   └── ApplicationDbContext.cs    # IdentityDbContext subclass (InMemory provider)
│
├── Models/
│   ├── InventoryItem.cs           # Inventory record (name, dept, qty)
│   └── LoginViewModel.cs          # Login form model (email, password, remember-me)
│
├── Controllers/
│   ├── HomeController.cs          # GET /  (public)
│   ├── AccountController.cs       # Login, Logout, AccessDenied (uses SignInManager)
│   └── InventoryController.cs     # Browse, Admin, Executive, Department
│
└── Views/
    ├── _ViewImports.cshtml        # Global usings & tag-helper registration
    ├── _ViewStart.cshtml          # Default layout assignment
    ├── Shared/
    │   └── _Layout.cshtml         # Navbar, inline styles, user-info badges
    ├── Home/
    │   └── Index.cshtml           # Landing page with credential table + auth matrix
    ├── Account/
    │   ├── Login.cshtml           # Login form styled to match app theme
    │   └── AccessDenied.cshtml    # 403 page showing user's claims for debugging
    └── Inventory/
        ├── Index.cshtml           # Browse all items     (Role: User or Admin)
        ├── Admin.cshtml           # Admin management     (Role: Admin)
        ├── Executive.cshtml       # Executive view       (Policy: SeniorStaff)
        └── Department.cshtml      # Dept-filtered items  (Claims-based)
```

---

## Seeded Accounts

The `SeedDataAsync` function in `Program.cs` runs at startup and populates the InMemory database with two users. Since the database lives in memory, it is recreated fresh on every application restart.

| Email                    | Password    | Role    | Department | Seniority |
| ------------------------ | ----------- | ------- | ---------- | --------- |
| **admin@gearvault.com**  | `Admin@123` | Admin   | IT         | 10 years  |
| **user@gearvault.com**   | `User@123`  | User    | HR         | 2 years   |

---

## Routes & Authorization Rules

| Route                    | Attribute / Gate                        | admin@gearvault.com | user@gearvault.com |
| ------------------------ | --------------------------------------- | ------------------- | ------------------ |
| `/`                      | Anonymous                               | Allowed             | Allowed            |
| `/Inventory`             | `[Authorize(Roles = "User,Admin")]`     | Allowed             | Allowed            |
| `/Inventory/Admin`       | `[Authorize(Roles = "Admin")]`          | Allowed             | **Denied**         |
| `/Inventory/Executive`   | `[Authorize(Policy = "SeniorStaff")]`   | Allowed (10yr)      | **Denied** (2yr)   |
| `/Inventory/Department`  | `[Authorize]` + claims filter in code   | Sees IT items       | Sees HR items      |

---

## Key Design Decisions

### ASP.NET Core Identity vs Raw Cookie Auth

The [previous CookieAuthDemo](../CookieAuthDemo/) used raw `CookieAuthenticationDefaults` with a hand-built `ClaimsIdentity`. This project uses the full Identity stack:

| Aspect                  | CookieAuthDemo                    | IdentityAuthDemo (this project)       |
| ------------------------ | --------------------------------- | ------------------------------------- |
| User store               | `List<MockUser>` singleton        | `AspNetUsers` table via EF Core       |
| Password handling         | Plain-text comparison             | Hashed with `PasswordHasher<T>`       |
| Sign-in                  | Manual `HttpContext.SignInAsync()` | `SignInManager.PasswordSignInAsync()`  |
| Roles                    | Hardcoded in claims list          | `AspNetRoles` + `AspNetUserRoles`     |
| Custom claims             | Added directly to `ClaimsIdentity`| `AspNetUserClaims` table              |
| Cookie management         | Manual configuration              | Managed by Identity middleware        |

### EF Core InMemory Provider

`UseInMemoryDatabase("GearVaultDb")` creates a lightweight in-process database that requires no external dependencies. The trade-off: data is lost on restart, and the InMemory provider does not enforce relational constraints. This is ideal for demos and testing.

### SeniorStaff Policy

Defined in `Program.cs` using `RequireAssertion`:

```csharp
options.AddPolicy("SeniorStaff", policy =>
    policy.RequireAssertion(context =>
    {
        var seniorityClaim = context.User.FindFirst("Seniority");
        return seniorityClaim is not null
               && int.TryParse(seniorityClaim.Value, out var years)
               && years >= 5;
    }));
```

This reads the custom `"Seniority"` claim from the user's cookie and performs an integer comparison. The admin user (Seniority 10) passes; the standard user (Seniority 2) is denied.

---

## How ASP.NET Core Identity Authentication Works

### The Identity Stack Architecture

```
┌──────────────────────────────────────────────────────────┐
│                    Your Application                       │
│  Controllers, [Authorize] attributes, User.Claims         │
├──────────────────────────────────────────────────────────┤
│                  Authorization Middleware                  │
│  Evaluates Roles, Policies, Claims against ClaimsPrincipal│
├──────────────────────────────────────────────────────────┤
│                 Authentication Middleware                  │
│  Reads cookie → decrypts → rebuilds ClaimsPrincipal       │
├──────────────────────────────────────────────────────────┤
│               ASP.NET Core Identity Services              │
│  UserManager<T>   SignInManager<T>   RoleManager<T>       │
├──────────────────────────────────────────────────────────┤
│                Entity Framework Core Stores               │
│  AspNetUsers  AspNetRoles  AspNetUserRoles                │
│  AspNetUserClaims  AspNetUserLogins  AspNetUserTokens     │
├──────────────────────────────────────────────────────────┤
│               Database Provider (InMemory)                │
└──────────────────────────────────────────────────────────┘
```

### Phase 1: Startup — Seeding Users into the InMemory Database

```
Application Start
      │
      ▼
  SeedDataAsync() runs
      │
      ├── RoleManager.CreateAsync("Admin")
      │     → INSERT into AspNetRoles (InMemory)
      │
      ├── RoleManager.CreateAsync("User")
      │     → INSERT into AspNetRoles (InMemory)
      │
      ├── UserManager.CreateAsync(admin, "Admin@123")
      │     │
      │     ├── PasswordHasher hashes "Admin@123"
      │     │     → bcrypt/PBKDF2 hash stored in AspNetUsers.PasswordHash
      │     │
      │     ├── UserManager.AddToRoleAsync(admin, "Admin")
      │     │     → INSERT into AspNetUserRoles
      │     │
      │     └── UserManager.AddClaimsAsync(admin, [...])
      │           → INSERT into AspNetUserClaims
      │           → { Type: "Department", Value: "IT" }
      │           → { Type: "Seniority",  Value: "10" }
      │
      └── (same for user@gearvault.com)
```

### Phase 2: Login — Identity's SignInManager

```
Browser                                    Server
  │                                          │
  │  POST /Account/Login                     │
  │  Body: Email=admin@gearvault.com         │
  │        Password=Admin@123                │
  │        + AntiForgeryToken                │
  │ ───────────────────────────────────────> │
  │                                          │
  │                                          │  AccountController.Login() calls:
  │                                          │  SignInManager.PasswordSignInAsync()
  │                                          │
  │                                          │    Step 1: UserManager.FindByNameAsync()
  │                                          │      → SELECT from AspNetUsers (InMemory)
  │                                          │      → Found: admin user record
  │                                          │
  │                                          │    Step 2: PasswordHasher.VerifyHashedPassword()
  │                                          │      → Hashes the input "Admin@123"
  │                                          │      → Compares against stored hash
  │                                          │      → Match ✅
  │                                          │
  │                                          │    Step 3: Build ClaimsPrincipal
  │                                          │      → UserManager.GetClaimsAsync(user)
  │                                          │        → SELECT from AspNetUserClaims
  │                                          │      → UserManager.GetRolesAsync(user)
  │                                          │        → SELECT from AspNetUserRoles + AspNetRoles
  │                                          │      → Combines into ClaimsIdentity:
  │                                          │        {
  │                                          │          Name:       "admin@gearvault.com"
  │                                          │          Role:       "Admin"
  │                                          │          Department: "IT"
  │                                          │          Seniority:  "10"
  │                                          │          + internal: UserId, SecurityStamp
  │                                          │        }
  │                                          │
  │                                          │    Step 4: HttpContext.SignInAsync()
  │                                          │      → Serialize ClaimsPrincipal
  │                                          │      → Encrypt with Data Protection API
  │                                          │      → Set as cookie on response
  │                                          │
  │  302 Redirect → /                        │
  │  Set-Cookie: GearVault.Auth=<encrypted>  │
  │    path=/; httponly; samesite=lax         │
  │ <─────────────────────────────────────── │
```

**Key difference from raw cookie auth**: With Identity, `SignInManager` performs all of steps 1-4 internally. You do not manually build the `ClaimsIdentity` — Identity's `ClaimsPrincipalFactory` assembles it from the database tables automatically.

### Phase 3: Authenticated Request — Cookie Decrypted Into Claims

```
Browser                                    Server
  │                                          │
  │  GET /Inventory                          │
  │  Cookie: GearVault.Auth=<encrypted>      │
  │ ───────────────────────────────────────> │
  │                                          │
  │                                          │  UseAuthentication() middleware:
  │                                          │    → Reads cookie from request headers
  │                                          │    → Decrypts with Data Protection API
  │                                          │    → Deserializes into ClaimsPrincipal
  │                                          │    → Sets HttpContext.User = principal
  │                                          │    (No database query — all from cookie)
  │                                          │
  │                                          │  UseAuthorization() middleware:
  │                                          │    → [Authorize(Roles = "User,Admin")]
  │                                          │    → Checks ClaimTypes.Role
  │                                          │    → "Admin" matches "User,Admin" ✅
  │                                          │    → ALLOW
  │                                          │
  │                                          │  InventoryController.Index() executes
  │                                          │
  │  200 OK (Inventory HTML)                 │
  │ <─────────────────────────────────────── │
```

**Important**: After login, the authentication middleware **never queries the database** on normal requests. The claims are embedded in the encrypted cookie itself. This is why cookie auth is stateless and fast — but also why you must sign the user out and re-sign them in if their roles or claims change.

### Phase 4: Authorization Denied — 403 Forbid

```
Browser                                    Server
  │                                          │
  │  GET /Inventory/Admin                    │
  │  Cookie: (signed in as user@)            │
  │ ───────────────────────────────────────> │
  │                                          │
  │                                          │  Authentication ✅ (user@ is valid)
  │                                          │
  │                                          │  Authorization:
  │                                          │    [Authorize(Roles = "Admin")]
  │                                          │    User's role = "User"
  │                                          │    "User" ∈ "Admin"?  ❌ NO
  │                                          │    → FORBID
  │                                          │
  │  302 → /Account/AccessDenied             │
  │ <─────────────────────────────────────── │
```

### Phase 5: Policy Evaluation

```
Browser                                    Server
  │                                          │
  │  GET /Inventory/Executive                │
  │  Cookie: (signed in as user@,            │
  │           Seniority=2)                   │
  │ ───────────────────────────────────────> │
  │                                          │
  │                                          │  Authentication ✅
  │                                          │
  │                                          │  Authorization:
  │                                          │    [Authorize(Policy = "SeniorStaff")]
  │                                          │    → RequireAssertion runs:
  │                                          │      FindFirst("Seniority") → "2"
  │                                          │      int.Parse("2") → 2
  │                                          │      2 >= 5?  ❌ NO
  │                                          │    → FORBID
  │                                          │
  │  302 → /Account/AccessDenied             │
  │ <─────────────────────────────────────── │
```

### Phase 6: Claims-Based Data Filtering

```
Browser                                    Server
  │                                          │
  │  GET /Inventory/Department               │
  │  Cookie: (signed in as admin@,           │
  │           Department=IT)                 │
  │ ───────────────────────────────────────> │
  │                                          │
  │                                          │  Authentication ✅
  │                                          │  Authorization ✅ ([Authorize] — any user)
  │                                          │
  │                                          │  Controller logic:
  │                                          │    dept = User.FindFirst("Department")
  │                                          │         → "IT"
  │                                          │    filtered = inventory
  │                                          │      .Where(i => i.Department == "IT")
  │                                          │
  │                                          │  Only IT items returned
  │                                          │
  │  200 OK (IT items only)                  │
  │ <─────────────────────────────────────── │
```

This pattern — passing the authorization gate but filtering data by claims — is common in multi-tenant systems.

### Phase 7: Logout

```
Browser                                    Server
  │                                          │
  │  POST /Account/Logout                    │
  │  Cookie: GearVault.Auth=<encrypted>      │
  │  + AntiForgeryToken                      │
  │ ───────────────────────────────────────> │
  │                                          │
  │                                          │  SignInManager.SignOutAsync()
  │                                          │    → calls HttpContext.SignOutAsync()
  │                                          │    → expires the cookie
  │                                          │
  │  302 Redirect → /                        │
  │  Set-Cookie: GearVault.Auth=;            │
  │    expires=Thu, 01 Jan 1970 ...          │
  │ <─────────────────────────────────────── │
```

---

## Identity Database Tables (InMemory)

Even though we use InMemory, Identity creates the same logical table structure it would with SQL Server:

```
AspNetUsers            AspNetRoles           AspNetUserRoles
┌──────────────┐       ┌──────────────┐      ┌────────────────────┐
│ Id (PK)      │       │ Id (PK)      │      │ UserId (FK → Users)│
│ UserName     │       │ Name         │      │ RoleId (FK → Roles)│
│ Email        │       │ NormalizedName│      └────────────────────┘
│ PasswordHash │       └──────────────┘
│ SecurityStamp│                              AspNetUserClaims
│ ...          │                              ┌────────────────────┐
└──────────────┘                              │ Id (PK)            │
                                              │ UserId (FK → Users)│
                                              │ ClaimType          │
                                              │ ClaimValue         │
                                              └────────────────────┘
```

The seed function writes to these tables via `UserManager` and `RoleManager`. At login, `SignInManager` reads from them to build the `ClaimsPrincipal`.

---

## Middleware Pipeline Order

The order in `Program.cs` is critical:

```csharp
app.UseAuthentication();   // 1. Reads cookie → builds ClaimsPrincipal
app.UseAuthorization();    // 2. Evaluates [Authorize] against the principal
```

Swapping these causes authorization to always see an anonymous user, so every protected route would redirect to login even with a valid cookie.

---

## How to Run

```bash
cd IdentityAuthDemo
dotnet run
```

Open the URL shown in the console (typically `https://localhost:5001` or `http://localhost:5000`).

Since the database is InMemory, the seeded users are recreated fresh on every restart. No migrations or database setup needed.

---

## Authentication vs Authorization — Summary

| Concept            | Question It Answers    | Identity Mechanism                                                    |
| ------------------ | ---------------------- | --------------------------------------------------------------------- |
| **Authentication** | *"Who is this user?"*  | `SignInManager` validates credentials → issues encrypted cookie       |
| **Authorization**  | *"Are they allowed?"*  | `[Authorize]` + policies evaluate claims embedded in the cookie       |

Authentication establishes **identity**. Authorization enforces **permissions**. The encrypted cookie is the transport that carries the identity (as claims) between browser and server on every request — no session state or database lookup required after login.
