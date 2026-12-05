# Planlight

Planlight is a web app for an architectural visualization studio. Clients order interior and
exterior renders online, and the studio plans, tracks and delivers the work room by room.

- **Clients** upload drawings or 3D files, follow each order and accept renders or ask for changes.
- **Managers** take orders, split them into scenes (one per room), fix the hours before work
  starts and check every render before the client sees it.
- **Visualizers** rate their scenes, log their time and upload render versions.
- **Admins** manage users and roles and read the audit log.

"ArchViz" is the code name of the solution and the API; "Planlight" is the name people see.

## Stack

| Part | Technology |
| --- | --- |
| API | ASP.NET Core 8, clean architecture (Domain, Application, Infrastructure, Api) |
| Data | PostgreSQL with Entity Framework Core 8 |
| Auth | ASP.NET Core Identity, JWT access tokens and refresh tokens |
| Real time | SignalR notifications, with an optional Redis backplane |
| Estimates | ML.NET regression model that suggests hours for a scene |
| Web client | Angular 22: standalone components, signals, zoneless |
| Tests | NUnit: domain unit tests and HTTP integration tests against PostgreSQL |

## Repository layout

```
ArchViz.Api/             HTTP API: controllers, auth setup, SignalR hub, Swagger
ArchViz.Application/     Use cases grouped by feature (Orders, Scenes, Delivery, Estimation, ...)
ArchViz.Domain/          Entities and business rules
ArchViz.Infrastructure/  EF Core, Identity, file storage, ML predictor, migrations
ArchViz.ModelTrainer/    Console app that trains the hours model from a CSV
ArchViz.Tests/           Unit and integration tests
archviz-web/             Angular web client
Dockerfile               Container image for the API
```

## Order workflow

1. A client submits an order with files (PDF, DWG, SketchUp, Revit, Blender, 3ds Max).
2. A manager claims it and creates a scene for each room with its requirements.
3. A visualizer is assigned and rates the scene; the ML model suggests the hours.
4. The manager approves the hours plan, and the visualizer starts work and logs time.
5. The visualizer uploads render versions. The manager reviews them before the client sees them.
6. The client accepts a render or requests changes in the order chat. A change outside the brief
   gets a new plan first.

Cancellations and transfers go through requests that a manager decides on. Every change is
written to the audit log, and participants get real-time notifications.

## Getting started

### Requirements

- .NET 8 SDK
- Node.js 22+ and npm
- PostgreSQL 14+
- Redis (optional, only to run several API instances)

### 1. Configure the API

Secrets are kept in .NET User Secrets, never in `appsettings.json`:

```bash
cd ArchViz.Api
dotnet user-secrets set "ConnectionStrings:ArchViz" "Host=localhost;Database=archviz;Username=<user>;Password=<password>"
dotnet user-secrets set "Jwt:Key" "<a random key of at least 32 characters>"
```

Optional settings:

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:Redis` | SignalR backplane for several API instances |
| `Seed:AdminEmail` | Gives the Admin role to this registered user on start |
| `Seed:DemoPassword` | Creates one demo account per role with this password |
| `Storage:RootPath` | Folder for uploaded files |
| `Cors:AllowedOrigins` | Origins allowed to call the API (default `http://localhost:4200`) |

### 2. Create the database

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project ArchViz.Infrastructure --startup-project ArchViz.Api
```

### 3. Run the API

```bash
dotnet run --project ArchViz.Api --launch-profile https
```

The API listens on `https://localhost:7210`. In development, Swagger UI is at
`https://localhost:7210/swagger`, and a health check is at `/health`.

### 4. Run the web client

```bash
cd archviz-web
npm install
npm start
```

Open `http://localhost:4200`. The dev server sends `/api` and `/hubs` to the API on port 7210
(`proxy.conf.json`).

## Tests

```bash
dotnet test
```

Integration tests create a temporary PostgreSQL database and drop it afterwards. They read the
connection from the `ARCHVIZ_TEST_CONNECTION_STRING` environment variable or, if it isn't set,
from the API User Secrets with a different database name. The database user needs permission to
create databases.

## Hours model

`ArchViz.ModelTrainer` trains the ML.NET model from
`ArchViz.ModelTrainer/Data/ArchViz_Synthetic_Training_Data.csv` (synthetic data). The trained model
ships as `ArchViz.Api/Models/ArchVizHoursModel.zip`. Its estimate is only a suggestion: a manager
always sets the final hours.

```bash
dotnet run --project ArchViz.ModelTrainer
```

## Docker

```bash
docker build -t planlight-api .
docker run -p 8080:8080 \
  -e ConnectionStrings__ArchViz="Host=...;Database=archviz;Username=...;Password=..." \
  -e Jwt__Key="<signing key>" \
  -v planlight-files:/data/files \
  planlight-api
```

The image holds no secrets. Uploaded files are stored in `/data/files`, so mount a volume there.

## Credits

The landing page uses stand-in photographs from Unsplash under the Unsplash License. The full list
of photographers is in the page footer.
