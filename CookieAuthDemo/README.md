# Cookie Authentication & Authorization Demo — ASP.NET Core 9 MVC

A lightweight ASP.NET Core 9 MVC application that demonstrates **Cookie Authentication** (without ASP.NET Identity) and multiple **Authorization** strategies: role-based, policy-based, and claims-based filtering.

---

## Project Structure

```
CookieAuthDemo/
├── CookieAuthDemo.csproj          # .NET 9 Web SDK project file
├── Program.cs                     # App entry — services, auth, middleware pipeline
├── README.md
│
├── Models/
│   ├── MockUser.cs                # In-memory user record (username, role, dept, seniority)
│   ├── InventoryItem.cs           # In-memory inventory record (name, dept, qty)
│   └── LoginViewModel.cs          # Form model for the login page
│
├── Controllers/
│   ├── HomeController.cs          # GET /  (anonymous)
│   ├── AccountController.cs       # Login, Logout, AccessDenied
│   └── InventoryController.cs     # Browse, Admin, Executive, Department
│
└── Views/
    ├── _ViewImports.cshtml        # Global usings & tag-helper registration
    ├── _ViewStart.cshtml          # Default layout assignment
    ├── Shared/
    │   └── _Layout.cshtml         # Navbar, inline CSS, user-info badges
    ├── Home/
    │   └── Index.cshtml           # Landing page (anonymous)
    ├── Account/
    │   ├── Login.cshtml           # Login form with quick-reference credentials
    │   └── AccessDenied.cshtml    # 403 page — shows the user's current claims
    └── Inventory/
        ├── Index.cshtml           # Browse inventory  (Role: User or Admin)
        ├── Admin.cshtml           # Manage inventory  (Role: Admin)
        ├── Executive.cshtml       # Executive request  (Policy: SeniorStaff)
        └── Department.cshtml      # Dept-filtered gear (Claims-based)
```

---

## Mock Users

All three users share the same password: **`pass123`**

| Username    | Role    | Department | Seniority | Can Access                                    |
| ----------- | ------- | ---------- | --------- | --------------------------------------------- |
| **alice**   | User    | IT         | 1 year     | Browse Inventory, IT Dept Gear                |
| **bob**     | Admin   | HR         | 5 years    | Everything (Browse, Manage, Executive, HR Gear) |
| **charlie** | User    | HR         | 10 years   | Browse Inventory, Executive, HR Dept Gear     |

---

## Routes & Authorization Rules

| Route                  | Controller Action            | Authorization Attribute                | Who Gets In            |
| ---------------------- | ---------------------------- | -------------------------------------- | ---------------------- |
| `/`                    | `Home/Index`                 | Anonymous (no attribute)               | Everyone               |
| `/Account/Login`       | `Account/Login`              | Anonymous                              | Everyone               |
| `/Inventory`           | `Inventory/Index`            | `[Authorize(Roles = "User,Admin")]`    | alice, bob, charlie    |
| `/Inventory/Admin`     | `Inventory/Admin`            | `[Authorize(Roles = "Admin")]`         | bob                    |
| `/Inventory/Executive` | `Inventory/Executive`        | `[Authorize(Policy = "SeniorStaff")]`  | bob, charlie           |
| `/Inventory/Department`| `Inventory/Department`       | `[Authorize]` + claims filter in code  | Any authenticated user |

---

## Key Design Decisions

### No ASP.NET Identity
This demo uses raw `CookieAuthenticationDefaults` instead of the full ASP.NET Identity stack (no EF Core, no database migrations, no `UserManager<T>`). This keeps the focus on how the cookie and claims pipeline works underneath.

### In-Memory Data
Both the user store (`List<MockUser>`) and the inventory store (`List<InventoryItem>`) are registered as singletons in DI. There is no database. Data resets every time the app restarts.

### Three Authorization Strategies in One App

1. **Role-based** — `[Authorize(Roles = "Admin")]` checks the `ClaimTypes.Role` claim on the cookie.
2. **Policy-based** — The `"SeniorStaff"` policy is registered in `Program.cs` with `RequireAssertion`. It reads the custom `"Seniority"` claim and requires a value greater than 4.
3. **Claims-based filtering** — The `/Inventory/Department` action reads the `"Department"` claim from the user principal and filters the inventory list server-side. The authorization gate only requires authentication; the data filtering happens in application logic.

### Anti-Forgery Tokens
All `POST` forms (Login, Logout) include `@Html.AntiForgeryToken()` and controllers use `[ValidateAntiForgeryToken]` to protect against cross-site request forgery.

### ReturnUrl Safety
The login action checks `Url.IsLocalUrl(returnUrl)` before redirecting, preventing open-redirect attacks.

---

## How Cookie Authentication & Authorization Works

Below is a step-by-step walkthrough of the entire flow between the **browser (client)** and the **ASP.NET Core server**.

### Phase 1: Unauthenticated Request

```
Browser                                 Server
  │                                       │
  │  GET /Inventory                       │
  │ ────────────────────────────────────> │
  │                                       │  1. Middleware runs UseAuthentication()
  │                                       │     → No cookie found on the request
  │                                       │     → HttpContext.User is anonymous
  │                                       │
  │                                       │  2. Middleware runs UseAuthorization()
  │                                       │     → [Authorize] attribute present
  │                                       │     → User is NOT authenticated
  │                                       │     → CHALLENGE result triggered
  │                                       │
  │  302 Redirect                         │
  │  Location: /Account/Login             │
  │    ?ReturnUrl=%2FInventory            │
  │ <──────────────────────────────────── │
  │                                       │
  │  GET /Account/Login?ReturnUrl=...     │
  │ ────────────────────────────────────> │
  │                                       │
  │  200 OK  (Login HTML form)            │
  │ <──────────────────────────────────── │
```

The cookie middleware's `LoginPath` option (`/Account/Login`) controls where the 302 redirect goes. The original URL is preserved in the `ReturnUrl` query parameter.

### Phase 2: Login (Cookie Issuance)

```
Browser                                 Server
  │                                       │
  │  POST /Account/Login                  │
  │  Body: Username=bob&Password=pass123  │
  │  + AntiForgeryToken                   │
  │ ────────────────────────────────────> │
  │                                       │  1. AccountController.Login() runs
  │                                       │  2. Looks up "bob" in List<MockUser>
  │                                       │  3. Password matches → build claims:
  │                                       │
  │                                       │     ClaimsIdentity {
  │                                       │       ClaimTypes.Name  = "bob"
  │                                       │       ClaimTypes.Role  = "Admin"
  │                                       │       "Department"     = "HR"
  │                                       │       "Seniority"      = "5"
  │                                       │     }
  │                                       │
  │                                       │  4. HttpContext.SignInAsync()
  │                                       │     → Serializes the ClaimsPrincipal
  │                                       │     → Encrypts it with Data Protection API
  │                                       │     → Sets it as a cookie in the response
  │                                       │
  │  302 Redirect to /Inventory           │
  │  Set-Cookie: CookieAuthDemo.Auth=     │
  │    <encrypted-base64-blob>;           │
  │    path=/; httponly; samesite=lax      │
  │ <──────────────────────────────────── │
```

**What's inside the cookie:**
- The cookie value is NOT plain text. ASP.NET Core's Data Protection API encrypts and signs the serialized `ClaimsPrincipal` using machine-specific keys.
- The cookie is marked `HttpOnly` (JavaScript cannot read it) and `SameSite=Lax` (mitigates CSRF for cross-origin GET requests).

### Phase 3: Authenticated + Authorized Request

```
Browser                                 Server
  │                                       │
  │  GET /Inventory                       │
  │  Cookie: CookieAuthDemo.Auth=<blob>   │
  │ ────────────────────────────────────> │
  │                                       │  1. UseAuthentication() middleware:
  │                                       │     → Reads the cookie from the request
  │                                       │     → Decrypts & deserializes it
  │                                       │     → Rebuilds the ClaimsPrincipal
  │                                       │     → Sets HttpContext.User = principal
  │                                       │
  │                                       │  2. UseAuthorization() middleware:
  │                                       │     → [Authorize(Roles = "User,Admin")]
  │                                       │     → Checks ClaimTypes.Role == "Admin"
  │                                       │     → ✅ PASS — proceed to action
  │                                       │
  │                                       │  3. InventoryController.Index() runs
  │                                       │     → Returns full inventory list
  │                                       │
  │  200 OK  (Inventory HTML)             │
  │ <──────────────────────────────────── │
```

### Phase 4: Authenticated but FORBIDDEN

```
Browser                                 Server
  │                                       │
  │  GET /Inventory/Executive             │
  │  Cookie: CookieAuthDemo.Auth=<blob>   │
  │  (signed in as alice, Seniority=1)    │
  │ ────────────────────────────────────> │
  │                                       │  1. UseAuthentication() → user = alice ✅
  │                                       │
  │                                       │  2. UseAuthorization()
  │                                       │     → Policy "SeniorStaff" runs:
  │                                       │       RequireAssertion checks
  │                                       │       Seniority claim = "1"
  │                                       │       1 > 4?  ❌ NO
  │                                       │     → FORBID result triggered
  │                                       │
  │  302 Redirect                         │
  │  Location: /Account/AccessDenied      │
  │ <──────────────────────────────────── │
```

The distinction here:
- **401 Challenge** = "Who are you? Go log in." (unauthenticated)
- **403 Forbid** = "I know who you are, but you don't have permission." (unauthorized)

### Phase 5: Claims-Based Data Filtering

```
Browser                                 Server
  │                                       │
  │  GET /Inventory/Department            │
  │  Cookie: (signed in as alice)         │
  │ ────────────────────────────────────> │
  │                                       │  1. Authentication ✅  (alice exists)
  │                                       │  2. Authorization ✅   ([Authorize] — any user)
  │                                       │  3. Controller logic:
  │                                       │     dept = User.FindFirst("Department")
  │                                       │          → "IT"
  │                                       │     filtered = inventory
  │                                       │       .Where(i => i.Department == "IT")
  │                                       │
  │  200 OK  (only IT items shown)        │
  │ <──────────────────────────────────── │
```

This is different from the role/policy checks. The authorization middleware lets the request through (any authenticated user is allowed), but the **application code** reads the claims and filters the data. This is a common pattern for multi-tenant or department-scoped data.

### Phase 6: Logout (Cookie Removal)

```
Browser                                 Server
  │                                       │
  │  POST /Account/Logout                │
  │  Cookie: CookieAuthDemo.Auth=<blob>   │
  │  + AntiForgeryToken                   │
  │ ────────────────────────────────────> │
  │                                       │  1. HttpContext.SignOutAsync()
  │                                       │     → Tells the cookie handler to
  │                                       │       expire/delete the cookie
  │                                       │
  │  302 Redirect to /                    │
  │  Set-Cookie: CookieAuthDemo.Auth=;    │
  │    expires=Thu, 01 Jan 1970 ...       │
  │ <──────────────────────────────────── │
```

The server sends back a `Set-Cookie` header with an expiration date in the past, which tells the browser to delete the cookie.

---

## Middleware Pipeline Order (Critical)

The order in `Program.cs` matters. Authentication **must** run before Authorization:

```
app.UseRouting();
app.UseAuthentication();   // ← Reads cookie, builds ClaimsPrincipal
app.UseAuthorization();    // ← Evaluates [Authorize] attributes against the principal
app.MapControllerRoute(...);
```

If you swap these two, authorization will always see an anonymous user and every protected route will redirect to login — even if the cookie is present.

---

## How to Run

```bash
cd CookieAuthDemo
dotnet run
```

Then open the URL shown in the console (typically `https://localhost:5001` or `http://localhost:5000`).

---

## Summary: Authentication vs Authorization

| Concept            | What It Answers        | ASP.NET Core Mechanism                          |
| ------------------ | ---------------------- | ----------------------------------------------- |
| **Authentication** | *"Who is this user?"*  | Cookie middleware decrypts the cookie → `ClaimsPrincipal` |
| **Authorization**  | *"Are they allowed?"*  | `[Authorize]` attributes + policies evaluate claims on the principal |

Authentication is about **identity**. Authorization is about **permissions**. The cookie is simply the transport mechanism that carries the identity (as encrypted claims) between the browser and the server on every HTTP request.
