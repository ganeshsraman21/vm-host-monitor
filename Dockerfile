# ---------- Stage 1: build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Copy only the project files first, then restore.
# Docker caches this layer, so packages are only re-downloaded when a .csproj changes.
COPY Directory.Build.props ./
COPY src/VmHostMonitor.Core/*.csproj           src/VmHostMonitor.Core/
COPY src/VmHostMonitor.Infrastructure/*.csproj src/VmHostMonitor.Infrastructure/
COPY src/VmHostMonitor.Api/*.csproj            src/VmHostMonitor.Api/
RUN dotnet restore src/VmHostMonitor.Api/VmHostMonitor.Api.csproj

# Now copy the source code and publish
COPY src/ ./src/
RUN dotnet publish src/VmHostMonitor.Api/VmHostMonitor.Api.csproj -c Release -o /app --no-restore

# ---------- Stage 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "VmHostMonitor.Api.dll"]
