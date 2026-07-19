## 📌 Archived Repository

**This repository has been archived and is now read-only.**

Development has moved to a new repository:

👉 **[Repository Name](https://github.com/ianoflynnautomation/bjjeire)**

### What You Should Do
- Clone or fork the new repository for the latest version and future contributions.
- This repository will remain available for historical reference.
- Please update your bookmarks, documentation, and links to point to the new location.

---

*Last updated: July 19, 2026*


# BJJ Éire

<p align="center">
  <img src="docs/bjjeire.jpg" alt="BJJ Éire" width="800" />
</p>

<p align="center">
  <strong>The open-source directory of Brazilian Jiu-Jitsu gyms, events, and competitions across Ireland.</strong>
</p>

<p align="center">
  <a href="https://github.com/ianoflynnautomation/bjjeire/actions/workflows/ci-main.yml"><img src="https://github.com/ianoflynnautomation/bjjeire/actions/workflows/ci-main.yml/badge.svg?branch=main" alt="CI Main Delivery" /></a>
  <a href="https://github.com/ianoflynnautomation/bjjeire/actions/workflows/ci-pr.yml"><img src="https://github.com/ianoflynnautomation/bjjeire/actions/workflows/ci-pr.yml/badge.svg" alt="CI PR Validation" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-green.svg" alt="License: MIT" /></a>
  <a href="https://dotnet.microsoft.com"><img src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet" alt=".NET 10" /></a>
  <a href="https://react.dev"><img src="https://img.shields.io/badge/React-19-61DAFB?logo=react" alt="React 19" /></a>
  <a href="https://www.typescriptlang.org"><img src="https://img.shields.io/badge/TypeScript-5.8-3178C6?logo=typescript" alt="TypeScript" /></a>
  <a href="https://www.mongodb.com"><img src="https://img.shields.io/badge/MongoDB-8-47A248?logo=mongodb" alt="MongoDB" /></a>
</p>

---

BJJ Éire helps the Irish BJJ community find a gym, plan their competition calendar, and stay up to date with seminars and open mats. It's built as a modern full-stack application — a React SPA served by Caddy, backed by a .NET 10 REST API and MongoDB, deployed to AKS via Flux GitOps behind Cloudflare.

## Features

- **Gyms** — browse and search BJJ gyms across all 32 counties
- **Events** — seminars, camps, and open mats with schedules and pricing
- **Competitions** — IBJJF, GrappleCity, and national league dates in one place
- **Stores** — where to buy gis, rashguards, and gear in Ireland
- **Search & filters** — filter by county, type, and date with paginated results
- **Light & dark themes** — with a distinctly Irish emerald-and-orange look

## Tech Stack

| Layer      | Technology |
|------------|------------|
| Frontend   | React 19, Vite 7, TypeScript, Tailwind CSS 4, TanStack Query v5, React Router 7 |
| Web server | Caddy (HTTP only — TLS terminated at Istio gateway / Cloudflare edge) |
| Backend    | .NET 10 Web API (Clean Architecture), MediatR, AutoMapper, MongoDB.Driver |
| Data       | MongoDB, idempotent JSON-file seeder |
| Delivery   | Docker, GHCR, GitHub Actions, Flux v2 GitOps on AKS, Istio, Cloudflare CDN |
| Dev tooling | .NET Aspire, Docker Compose, Minikube, Dev Container |

## Quick Start

### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop) (or Docker + Compose v2)
- A `.env` file copied from `.env.example`
- A `secrets/` directory containing `cert_password.txt` and `mongodb_password.txt`

### Run with Docker Compose

```bash
# Build and run from source
docker compose --profile app -f docker-compose.yml -f docker-compose.override.local.yml up --build --wait

# Seed the database with example data
docker compose --profile seed -f docker-compose.yml -f docker-compose.override.local.yml run --rm seeder

# Tear down
docker compose --profile app -f docker-compose.yml -f docker-compose.override.local.yml down
```

Or pull pre-built images from GHCR instead of building:

```bash
docker login ghcr.io

GHCR_OWNER=ianoflynnautomation \
docker compose --profile app \
  -f docker-compose.yml \
  -f docker-compose.override.ghcr.yml \
  up --pull always --wait
```

### Run on Minikube (Kubernetes)

For a production-like local cluster (Istio, Flux, the works), follow the
[Minikube local development guide](https://github.com/ianoflynnautomation/bjjeire-deploy/blob/main/bjj-eire/artifact/LOCAL_DEVELOPMENT.md) in the deploy repo.

## Local Development

Run the whole backend with .NET Aspire (API, service discovery, dashboard at `https://localhost:17191`):

```bash
dotnet dev-certs https --trust   # first time only
dotnet run --project src/BjjEire.Aspire.AppHost
```

Run the frontend dev server (`http://localhost:3000`):

```bash
cd src/bjjeire-app
npm install
npm run dev
```

### Useful commands

```bash
# Backend — restore, build, format check, full test suite
bash build-dotnet.sh
dotnet test BjjEire.sln --filter "Category=Unit"

# Frontend — typecheck, lint, prettier, vitest
bash build-react.sh
cd src/bjjeire-app && npm run lint && npm run typecheck && npm test
```

The project also uses OpenAPI-generated frontend types, Pact consumer tests, and Docker acceptance checks to catch API drift — see the [contract testing strategy](docs/contract-testing.md).

## Project Structure

```text
BjjEire.sln
src/
  BjjEire.Domain/          # Entities and domain logic (no dependencies)
  BjjEire.Application/     # Use cases — MediatR handlers, validation
  BjjEire.Infrastructure/  # MongoDB persistence, external services
  BjjEire.Api/             # Controllers, thin — delegates to MediatR
  BjjEire.Seeder/          # JSON seed data + idempotent seeding tool
  BjjEire.Aspire.AppHost/  # Local orchestration
  bjjeire-app/             # React SPA
tests/                     # Unit, integration, and contract tests
docker-compose.yml
```

Dependencies flow inward only: `Domain ← Application ← Infrastructure ← Api`.

## Contributing

Contributions are very welcome — especially **adding gyms, events, and competitions**. You don't need to write any code:

1. Add a JSON file under `src/BjjEire.Seeder/data/gyms/`, `data/bjj-events/`, `data/competitions/`, or `data/stores/` — copy the `_template.json` in that folder as a starting point
2. Give the document a stable 24-character hex `id` (generate one with `python3 -c "from bson import ObjectId; print(ObjectId())"`)
3. Validate locally: `dotnet run --project src/BjjEire.Seeder -- --validate` (no database needed)
4. Open a pull request — CI validates the JSON schema automatically, and a maintainer applies the seed to production after merge

> Heads-up: coordinates are GeoJSON, so the order is `[longitude, latitude]`.

For code changes, please open an issue first to discuss significant work, use [Conventional Commits](https://www.conventionalcommits.org) (`feat:`, `fix:`, `chore:` — enforced by commitlint), and follow TDD. Releases are automated with [release-please](https://github.com/googleapis/release-please) and semantic versioning. See [CONTRIBUTING.md](CONTRIBUTING.md) for full guidelines.

## Deployment & GitOps

The app runs on **Azure Kubernetes Service** and is delivered entirely via **Flux v2 GitOps**:

```text
User → Cloudflare CDN → Azure LB → Istio Gateway → HTTPRoute → Pod
```

- CI builds multi-platform images and pushes them to GHCR
- Flux ImageUpdateAutomation watches GHCR for new semver tags and opens PRs against the GitOps repo
- Istio handles ingress and pod-to-pod mTLS; cert-manager + ExternalDNS manage TLS and Cloudflare DNS
- External Secrets Operator syncs secrets from Azure Key Vault

### Related repositories

| Repo | Purpose |
|------|---------|
| [`bjjeire`](https://github.com/ianoflynnautomation/bjjeire) (this repo) | App source — API, frontend, seeder, CI/CD |
| [`bjjeire-deploy`](https://github.com/ianoflynnautomation/bjjeire-deploy) | Helm charts + Minikube local setup |
| [`bjjeire-gitops`](https://github.com/ianoflynnautomation/bjjeire-gitops) | Flux GitOps — HelmReleases, secrets, image automation |
| [`bjjeire-terraform-azurerm-aks`](https://github.com/ianoflynnautomation/bjjeire-terraform-azurerm-aks) | Terraform — AKS cluster and Azure infrastructure |
| [`bjjeire-tests`](https://github.com/ianoflynnautomation/bjjeire-tests) | Acceptance and end-to-end tests |

## Troubleshooting

- **API won't start / TLS errors** — trust the dev certificate: `dotnet dev-certs https --trust`, and check `secrets/cert_password.txt` matches your `.env`
- **Empty gym/event lists** — run the seeder (see [Quick Start](#quick-start)); it's idempotent, so re-running is safe
- **MongoDB only** — `docker compose --profile app up -d mongodb` starts just the database for use with `dotnet run`
- **Seeder can't connect** — set `ConnectionStrings__Mongodb` in your shell or `.env`; use `--dry-run` to preview changes without writing
- **Ports** — API on `https://localhost:5001`, frontend dev server on `http://localhost:3000`, Aspire dashboard on `https://localhost:17191`

## License

MIT — Copyright (c) BJJ Éire contributors. See [LICENSE](LICENSE) for details.

