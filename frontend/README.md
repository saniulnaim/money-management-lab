# Frontend: Money Management Lab

Angular 22 app for the lab. See the [root README](../README.md) for the full setup.

```powershell
npm install
npm start      # http://localhost:4200, /api is proxied to http://localhost:5000 (proxy.conf.json)
npm run build
```

- `src/app/features/issuing/` holds Issuing pages, the API service and models
- `src/app/shared/key-permissions/` is the reusable "restricted key permissions" card
- `src/app/core/api-error.ts` turns backend ProblemDetails into UI-friendly errors
