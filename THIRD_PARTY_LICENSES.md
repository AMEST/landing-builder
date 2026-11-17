# Third-party dependencies and licenses

The main project is distributed under the Unlicense (see [LICENSE](LICENSE)). This file lists the external dependencies and **runtime images** that are distributed under their own licenses. The exact license texts are in the official sources of each component; the list below is for reference only.

## Runtime images (Docker/podman)

| Image | Source | License |
|---|---|---|
| `mcr.microsoft.com/dotnet/aspnet:10.0` | Microsoft | .NET / Windows licenses (Microsoft Licensing) |
| `mcr.microsoft.com/dotnet/sdk:10.0` | Microsoft | .NET / Windows licenses (build stage) |
| `node:20-alpine` | Node.js | MIT (this container is only used on the build stage) |
| `mongo:7` | MongoDB | **SSPL-1.0** (MongoDB Community Server) |

> Note: MongoDB Community (image `mongo:7`) is distributed under the
> **Server Side Public License v1 (SSPL)**. If you use it commercially as a
> "database as a service", review the SSPL terms.

## Backend (.NET 10)

| Package | License |
|---|---|
| ASP.NET Core / Microsoft.AspNetCore.App (shared framework `Microsoft.NET.Sdk.Web`) | MIT |
| Microsoft.Extensions.* (Options, Logging.Abstractions, Memory, DependencyInjection) | MIT |
| MongoDB.Driver / MongoDB.Bson (v3.14.0; GridFS included in MongoDB.Driver) | Apache-2.0 |
| Riok.Mapperly (v3.4.0) | MIT |
| Scrypt.NET (v1.3.0) | ISC |
| Serilog.AspNetCore (v10.0.0) | Apache-2.0 |
| Serilog.Sinks.Console (v6.1.1) | Apache-2.0 |
| Skidbladnir.DataProtection.MongoDb (local adaptation in `backend/`; upstream license included there) | GPL-3.0 |
| Skidbladnir.Modules (v2.0.0; upstream repository license) | GPL-3.0 |

## Frontend (React + Vite)

| Package | License |
|---|---|
| react, react-dom (v18) | MIT |
| react-router-dom (v6) | MIT |
| zustand (v4) | MIT |
| @tanstack/react-query (v5) | MIT |
| react-hook-form (v7) | MIT |
| zod (v3) | MIT |
| @dnd-kit/core, @dnd-kit/sortable | MIT |
| @tiptap/react, @tiptap/starter-kit, @tiptap/pm (v3) | MIT |
| lucide-react | ISC |
| clsx | MIT |
| dompurify (v3) | Apache-2.0 **or** MPL-2.0 |
| tailwindcss, @tailwindcss/typography | MIT |
| vite (v5) | MIT |
| @vitejs/plugin-react | MIT |
| typescript (v5) | Apache-2.0 |
| vitest (v1), postcss, autoprefixer | MIT |
| @types/react, @types/react-dom, @types/dompurify (DefinitelyTyped) | MIT |

---

*The list may not include transitive dependencies. Each component is subject to the
license specified in its official repository/registry (NuGet, npm, Docker Hub).*
