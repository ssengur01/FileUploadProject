# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Services/Messaging/HR.Messaging.Telegram.API/HR.Messaging.Telegram.API.csproj", "src/Services/Messaging/HR.Messaging.Telegram.API/"]
COPY ["src/Services/Messaging/HR.Messaging.Domain/HR.Messaging.Domain.csproj", "src/Services/Messaging/HR.Messaging.Domain/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]

RUN dotnet restore "src/Services/Messaging/HR.Messaging.Telegram.API/HR.Messaging.Telegram.API.csproj"

COPY . .
WORKDIR "/src/src/Services/Messaging/HR.Messaging.Telegram.API"
RUN dotnet build "HR.Messaging.Telegram.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "HR.Messaging.Telegram.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Messaging.Telegram.API.dll"]
