# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/Services/Metadata/HR.Metadata.API/HR.Metadata.API.csproj", "src/Services/Metadata/HR.Metadata.API/"]
COPY ["src/Services/Metadata/HR.Metadata.Application/HR.Metadata.Application.csproj", "src/Services/Metadata/HR.Metadata.Application/"]
COPY ["src/Services/Metadata/HR.Metadata.Domain/HR.Metadata.Domain.csproj", "src/Services/Metadata/HR.Metadata.Domain/"]
COPY ["src/Services/Metadata/HR.Metadata.Infrastructure/HR.Metadata.Infrastructure.csproj", "src/Services/Metadata/HR.Metadata.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "src/Shared/HR.Shared.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]

RUN dotnet restore "src/Services/Metadata/HR.Metadata.API/HR.Metadata.API.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/Services/Metadata/HR.Metadata.API"
RUN dotnet build "HR.Metadata.API.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "HR.Metadata.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Metadata.API.dll"]
