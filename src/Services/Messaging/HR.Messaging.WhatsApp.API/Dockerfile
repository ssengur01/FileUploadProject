# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Services/Messaging/HR.Messaging.WhatsApp.API/HR.Messaging.WhatsApp.API.csproj", "src/Services/Messaging/HR.Messaging.WhatsApp.API/"]
COPY ["src/Services/Messaging/HR.Messaging.Domain/HR.Messaging.Domain.csproj", "src/Services/Messaging/HR.Messaging.Domain/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]

RUN dotnet restore "src/Services/Messaging/HR.Messaging.WhatsApp.API/HR.Messaging.WhatsApp.API.csproj"

COPY . .
WORKDIR "/src/src/Services/Messaging/HR.Messaging.WhatsApp.API"
RUN dotnet build "HR.Messaging.WhatsApp.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "HR.Messaging.WhatsApp.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Messaging.WhatsApp.API.dll"]
