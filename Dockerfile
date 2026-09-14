FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend-build
WORKDIR /src
COPY src/LandingBuilder.Api/LandingBuilder.Api.csproj src/LandingBuilder.Api/
COPY src/LandingBuilder.Core/LandingBuilder.Core.csproj src/LandingBuilder.Core/
COPY src/LandingBuilder.Data/LandingBuilder.Data.csproj src/LandingBuilder.Data/
COPY src/LandingBuilder.Shared/LandingBuilder.Shared.csproj src/LandingBuilder.Shared/
RUN dotnet restore src/LandingBuilder.Api/LandingBuilder.Api.csproj
COPY src/ src/
RUN dotnet publish src/LandingBuilder.Api/LandingBuilder.Api.csproj -c Release -o /dist/app

FROM node:20-alpine AS frontend-build
WORKDIR /app
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=backend-build /dist/app/ .
COPY --from=frontend-build /app/dist ./wwwroot
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "LandingBuilder.Api.dll"]