FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend-build
WORKDIR /src
COPY backend/LandingBuilder.Api/LandingBuilder.Api.csproj backend/LandingBuilder.Api/
COPY backend/LandingBuilder.Core/LandingBuilder.Core.csproj backend/LandingBuilder.Core/
COPY backend/LandingBuilder.Data/LandingBuilder.Data.csproj backend/LandingBuilder.Data/
COPY backend/LandingBuilder.Shared/LandingBuilder.Shared.csproj backend/LandingBuilder.Shared/
COPY backend/Skidbladnir.DataProtection.MongoDb/Skidbladnir.DataProtection.MongoDb.csproj backend/Skidbladnir.DataProtection.MongoDb/
RUN dotnet restore backend/LandingBuilder.Api/LandingBuilder.Api.csproj
COPY backend/ backend/
RUN dotnet publish backend/LandingBuilder.Api/LandingBuilder.Api.csproj -c Release -o /dist/app

FROM node:20-alpine AS frontend-build
WORKDIR /app
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=backend-build /dist/app/ .
COPY --from=frontend-build /app/dist ./wwwroot
COPY --from=frontend-build /app/artifacts/mcp ./mcp
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "LandingBuilder.Api.dll"]
