# ArchViz web

Angular 22 client for the ArchViz API. One app serves all four roles; the navigation shows the
sections of every role the signed-in user has.

## Run

1. Start the API with the `https` profile (it listens on `https://localhost:7210`):

   ```powershell
   dotnet run --project ArchViz.Api --launch-profile https
   ```

2. In another terminal:

   ```powershell
   cd archviz-web
   npm ci
   npm start
   ```

3. Open http://localhost:4200.

The dev server proxies `/api` and the SignalR hub `/hubs` to the API (`proxy.conf.json`), so the
browser talks to one origin and no CORS setup is needed in development.

Angular 22 supports Node.js 22 and 24 LTS. Other versions may work but print a warning.

## Demo accounts

In Development the API creates one account per role when `Seed:DemoPassword` is set in its
User Secrets: `admin@archviz.local`, `manager@archviz.local`, `visualizer@archviz.local`,
and `client@archviz.local`. All use that password; to see it, run from the solution folder:

```powershell
dotnet user-secrets list --project ArchViz.Api
```

To use another password, set it and delete the demo users first, because existing accounts keep
their password:

```powershell
dotnet user-secrets set --project ArchViz.Api "Seed:DemoPassword" "Your-Password-1"
```

## First users

Registration creates a Client. To get an administrator, register the account, set
`Seed:AdminEmail` to its email in the API User Secrets, and restart the API in Development.
The admin then gives Manager and Visualizer roles on the Users page and registers the ML model
on the ML models page (path `Models/ArchVizHoursModel.zip`). Changed roles apply after the user
signs in again.

In Development, confirmation and password reset emails are written to the API console log;
the links open the `/confirm-email` and `/reset-password` pages of this app.

## Structure

| Folder | Contents |
| --- | --- |
| `src/app/core` | API models, `ApiService` (one method per endpoint), `AuthService` (tokens, refresh), the HTTP interceptor, route guards, `NotificationsService` (SignalR) |
| `src/app/layout` | The signed-in layout with navigation and notification toasts |
| `src/app/shared` | Status badge, chat, materials, and render gallery used by several roles |
| `src/app/features` | Pages by role: `auth`, `client`, `manager`, `visualizer`, `admin`, and notifications; `landing` is the public page |

Sessions: the access token (10 minutes) and the refresh token are kept in `localStorage`. When the
API answers 401, the interceptor renews the pair once and repeats the request; if the renewal fails,
the user returns to the sign-in page.

## Landing page

Guests who open `/` see the public landing page (`src/app/features/landing`); a signed-in user goes
straight to their role's start page. Its motion uses GSAP with ScrollTrigger and Flip, and it rests
when the system asks for reduced motion. The photographs in `public/img/landing` are Unsplash
stand-ins, credited in the page footer, until the studio's own renders replace them.

## Build

```powershell
npm run build
```

The output is in `dist/archviz-web/browser`. In production, serve it from the same origin as the
API or set `Cors:AllowedOrigins` and `App:FrontendBaseUrl` in the API configuration.
