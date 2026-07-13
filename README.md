# Task Management API

A simple RESTful API built with **.NET 8** (ASP.NET Core Web API) for managing tasks tied to users, secured with **JWT authentication**.

## Features

- **JWT-based authentication** — register/login to get a token; every task/user endpoint requires it
- Full task CRUD scoped to the logged-in user by default: `Create`, `Read`, `Update`, `Delete`
- Each task has: `title`, `description`, `status`, `due_date`
- Tasks are associated with a user — defaults to the logged-in caller, but a task can be **created for, or reassigned to, another user** by passing `userId` in the request body
- Two dedicated listing endpoints:
  - `GET /api/tasks/all` — tasks for **all** users
  - `GET /api/tasks/my` — tasks for **your** user only
- Ownership enforcement: a user can only view/update/delete an individual task (`GET/PUT/DELETE /api/tasks/{id}`) if they currently own it — other users' tasks return `403 Forbidden`
- Swagger / OpenAPI UI with a built-in "Authorize" button for testing with a bearer token
- Runs out of the box using EF Core's **InMemory** database (no external DB setup required)
- A companion **xUnit test project** (`TaskManagementApi.Tests`) covering the auth services and all controllers

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Getting Started

```bash
cd TaskManagementApi
dotnet restore
dotnet run
```

By default the app launches at:
- `http://localhost:5080`
- `https://localhost:7080`

Swagger UI opens automatically at `/swagger`.

Two sample users are seeded automatically, both with password `Password123!`:
- `alice@example.com`
- `bob@example.com`

### ⚠️ Before deploying anywhere real

`appsettings.json` contains a placeholder `Jwt:Key`. Replace it with a long, random secret (32+ characters) and keep it out of source control — e.g. via `dotnet user-secrets`, environment variables, or a secrets manager:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "your-long-random-secret-here"
```

## Authentication Flow

1. **Register** (or log in with a seeded user) to get a JWT:

   ```http
   POST /api/auth/register
   Content-Type: application/json

   {
     "name": "Charlie Diaz",
     "email": "charlie@example.com",
     "password": "SuperSecret1"
   }
   ```

   or

   ```http
   POST /api/auth/login
   Content-Type: application/json

   {
     "email": "alice@example.com",
     "password": "Password123!"
   }
   ```

   Response:

   ```json
   {
     "token": "eyJhbGciOiJIUzI1NiIs...",
     "expiresAtUtc": "2026-07-13T14:00:00Z",
     "userId": 1,
     "name": "Alice Johnson",
     "email": "alice@example.com"
   }
   ```

2. **Send the token** on every subsequent request:

   ```http
   GET /api/tasks/my
   Authorization: Bearer eyJhbGciOiJIUzI1NiIs...
   ```

   In Swagger UI, click **Authorize** and paste the token (no need to type `Bearer ` — Swagger adds it).

## API Endpoints

### Auth (no token required)

| Method | Route                  | Description                             |
|--------|--------------------------|------------------------------------------|
| POST   | `/api/auth/register`   | Create an account, returns a JWT          |
| POST   | `/api/auth/login`      | Authenticate, returns a JWT               |

### Tasks (JWT required)

| Method | Route                | Description                                              |
|--------|-----------------------|-----------------------------------------------------------|
| GET    | `/api/tasks`         | Alias for `/api/tasks/my` (current user's tasks)           |
| GET    | `/api/tasks/my`      | Get all tasks belonging to the logged-in user (optional `?status=`) |
| GET    | `/api/tasks/all`     | Get tasks for **all** users (optional `?userId=` & `?status=`) |
| GET    | `/api/tasks/{id}`    | Get a single task — only if you own it (else `403`)        |
| POST   | `/api/tasks`         | Create a task, owned by the logged-in user                 |
| PUT    | `/api/tasks/{id}`    | Update a task — only if you own it (else `403`)             |
| DELETE | `/api/tasks/{id}`    | Delete a task — only if you own it (else `403`)             |

### Users (JWT required)

| Method | Route                | Description        |
|--------|-----------------------|---------------------|
| GET    | `/api/users`         | List all users      |
| GET    | `/api/users/{id}`    | Get a single user    |

### Task status values

`Pending`, `InProgress`, `Completed`, `Cancelled` (serialized as strings in JSON).

### Example: Create a task

```http
POST /api/tasks
Authorization: Bearer <token>
Content-Type: application/json

{
  "title": "Finish quarterly report",
  "description": "Compile Q3 metrics and send to finance",
  "status": "Pending",
  "dueDate": "2026-08-01T17:00:00Z"
}
```

If `userId` is omitted, the task is owned by whichever user the token belongs to. To create (or reassign) a task for a different user, include their id:

```http
POST /api/tasks
Authorization: Bearer <token>
Content-Type: application/json

{
  "title": "Review PR #482",
  "status": "Pending",
  "userId": 2
}
```

`userId` must reference an existing user, or the API returns `400 Bad Request`. The same `userId` field works on `PUT /api/tasks/{id}` to reassign an existing task to someone else.

### Example: Get my tasks vs. everyone's tasks

```http
GET /api/tasks/my
Authorization: Bearer <alice's token>
```
→ only Alice's tasks.

```http
GET /api/tasks/all
Authorization: Bearer <alice's token>
```
→ every task in the system, from every user (Alice's token just needs to be valid — no extra role is required).

## Switching to a persistent database (SQLite)

The project ships with `Microsoft.EntityFrameworkCore.Sqlite` already referenced. To persist data across restarts instead of using the InMemory provider:

1. In `Program.cs`, replace:
   ```csharp
   builder.Services.AddDbContext<AppDbContext>(options =>
       options.UseInMemoryDatabase("TaskManagementDb"));
   ```
   with:
   ```csharp
   builder.Services.AddDbContext<AppDbContext>(options =>
       options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));
   ```
2. Replace `db.Database.EnsureCreated();` in the startup seeding block with migrations:
   ```bash
   dotnet ef migrations add InitialCreate
   dotnet ef database update
   ```

## Running the Tests

A companion xUnit test project, `TaskManagementApi.Tests`, covers:

- `PasswordHasher` (hashing, verification, tampering/malformed-input handling)
- `TokenService` (JWT claims, issuer/audience, expiry)
- `AuthController` (register, login, duplicate email, bad credentials)
- `TasksController` (create/read/update/delete, ownership enforcement, assigning/reassigning tasks to other users, the `/all` and `/my` endpoints, filtering)
- `UsersController` (list/get users)

Run from the solution root:

```bash
dotnet test
```

Each test uses an isolated EF Core InMemory database, so tests don't interfere with each other.

## Project Structure

```
├── TaskManagementApi.sln
├── TaskManagementApi/
│   ├── Controllers/
│   │   ├── AuthController.cs
│   │   ├── TasksController.cs
│   │   └── UsersController.cs
│   ├── Data/
│   │   └── AppDbContext.cs
│   ├── DTOs/
│   │   ├── AuthDtos.cs
│   │   └── TaskDtos.cs
│   ├── Models/
│   │   ├── TaskItem.cs
│   │   ├── TaskStatusEnum.cs
│   │   └── User.cs
│   ├── Properties/
│   │   └── launchSettings.json
│   ├── Services/
│   │   ├── PasswordHasher.cs
│   │   └── TokenService.cs
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   ├── Program.cs
│   └── TaskManagementApi.csproj
└── TaskManagementApi.Tests/
    ├── Controllers/
    │   ├── AuthControllerTests.cs
    │   ├── TasksControllerTests.cs
    │   └── UsersControllerTests.cs
    ├── Services/
    │   ├── PasswordHasherTests.cs
    │   └── TokenServiceTests.cs
    ├── TestHelpers/
    │   └── TestHelpers.cs
    └── TaskManagementApi.Tests.csproj
```

## Notes

- Passwords are hashed with PBKDF2-SHA256 (100,000 iterations) + a random per-user salt — plaintext passwords are never stored.
- `PasswordHash` is marked `[JsonIgnore]` on the `User` model, so it's never returned by `/api/users`.
- Validation errors return `400 Bad Request`; missing resources return `404 Not Found`; accessing another user's task returns `403 Forbidden`; missing/invalid/expired tokens return `401 Unauthorized`.
- There's no role system here (e.g. "admin") — `/api/tasks/all` is available to any authenticated user by design, per the current requirements. Add an `IsAdmin`/role claim and an `[Authorize(Roles = "Admin")]` attribute if you need to restrict it later.
- CORS is open (`AllowAnyOrigin`) for ease of testing with front-end clients during development — tighten this for production.
