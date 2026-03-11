# IpaMonitoring Frontend Template

Vue 3 + TypeScript + Vite shell for IPAM and log observability UI.

## Structure
- `src/app/router`: navigation and route-level screens
- `src/modules/overview`: architecture landing page
- `src/modules/ipam`: IPAM dashboard UI + API client
- `src/modules/logs`: log explorer UI + API client
- `src/shared`: HTTP client and design tokens

## Run
```powershell
npm install
npm run dev
```

Set API endpoint via `.env`:
```env
VITE_API_BASE_URL=http://localhost:5062
```
