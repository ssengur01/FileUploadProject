# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/Services/Notification/HR.Notification.API/HR.Notification.API.csproj", "src/Services/Notification/HR.Notification.API/"]
COPY ["src/Services/Notification/HR.Notification.Application/HR.Notification.Application.csproj", "src/Services/Notification/HR.Notification.Application/"]
COPY ["src/Services/Notification/HR.Notification.Domain/HR.Notification.Domain.csproj", "src/Services/Notification/HR.Notification.Domain/"]
COPY ["src/Services/Notification/HR.Notification.Infrastructure/HR.Notification.Infrastructure.csproj", "src/Services/Notification/HR.Notification.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "src/Shared/HR.Shared.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]

RUN dotnet restore "src/Services/Notification/HR.Notification.API/HR.Notification.API.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/Services/Notification/HR.Notification.API"
RUN dotnet build "HR.Notification.API.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "HR.Notification.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Notification.API.dll"]
