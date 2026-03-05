# IPAMonitoring Template

Project template for a unified IPAM and Log Monitoring platform.

## Stack
- Backend: `C# / .NET 10` (modular monolith + clean architecture + queue-based ingestion)
- Frontend: `Vue 3 + TypeScript + Vite`
- Infrastructure: `PostgreSQL + ClickHouse + RabbitMQ + Redis`

## Start points
- Backend guide: `backend/README.md`
- Infra guide: `backend/infrastructure/README.md`
- Frontend guide: `frontend/README.md`
- Architecture decision: `docs/ARCHITECTURE.md`

## Quick start
```powershell
cd backend/infrastructure
copy .env.example .env
docker compose -f docker-compose.infrastructure.yml up -d

cd ..
dotnet restore IpaMonitoring.slnx
dotnet run --project src/IpaMonitoring.Api
dotnet run --project src/IpaMonitoring.Workers.LogIngestion

# new terminal
cd ..\frontend
npm install
npm run dev
```
