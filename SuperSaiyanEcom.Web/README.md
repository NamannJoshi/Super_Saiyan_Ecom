# SuperSaiyanEcom.Web

Angular 22 storefront and admin panel for the SuperSaiyanEcom API.

## Run locally

1. Start the app: `npm start`, then open **https://localhost:4200**.
   The backend is the deployed API at `https://super-saiyan-ecom.onrender.com` (no local API needed).
   To use a local API instead, point `target` in `proxy.conf.json` at `https://localhost:7134`
   (start it with `dotnet run --project ../SuperSaiyanEcom.Api --launch-profile https`).

The dev server runs over HTTPS and proxies `/api` to the API (`proxy.conf.json`). The browser therefore
sees a single origin, which the auth cookies (`Secure`, `SameSite=Strict`, `HttpOnly`) require. No
CORS setup is needed. Accept the dev certificate the first time.

## Auth model

- Login and refresh set two HttpOnly cookies: `access_token` (`Path=/api`, 15 min) and
  `refresh_token` (`Path=/api/auth`, 7 days). The app never sees or stores a token.
- At startup the app asks `GET /api/auth/me` who is signed in (`AuthService.restoreSession`).
- On a 401, `errorInterceptor` refreshes once and replays the request. Parallel 401s share one
  refresh, and a Web Lock keeps tabs from rotating the refresh token at the same moment, which the
  API would treat as token theft.
- Every API call sends `X-Requested-With: XMLHttpRequest`. The API rejects state-changing requests
  without it, as CSRF protection.

## Access control (mirrors the API)

| Route | Guard |
|---|---|
| `/`, `/products/:id`, auth pages | public (`guestGuard` keeps signed-in users off login/register) |
| `/cart`, `/checkout/**`, `/orders`, `/account/**` | `authGuard` |
| `/admin/**` | `roleGuard` with `data: { roles: ['Admin'] }` |

The guards use `canMatch`, so the admin chunk is never downloaded by non-admins. In templates,
`*appHasRole="'Admin'"` hides admin-only UI. All of this is UX only; the API enforces every rule.

## Scripts

- `npm start`: dev server
- `npm run build`: production build into `dist/SuperSaiyanEcom.Web/browser`
- `npm test`: unit tests (Vitest)

## Production

The root `Dockerfile` builds this app and copies it into the API's `wwwroot`. The API serves it,
with an `index.html` fallback for client routes, keeping one origin.
