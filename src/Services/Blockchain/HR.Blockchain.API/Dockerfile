FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER app
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["src/Services/Blockchain/HR.Blockchain.API/HR.Blockchain.API.csproj", "src/Services/Blockchain/HR.Blockchain.API/"]
COPY ["src/Services/Blockchain/HR.Blockchain.Infrastructure/HR.Blockchain.Infrastructure.csproj", "src/Services/Blockchain/HR.Blockchain.Infrastructure/"]
COPY ["src/Services/Blockchain/HR.Blockchain.Application/HR.Blockchain.Application.csproj", "src/Services/Blockchain/HR.Blockchain.Application/"]
COPY ["src/Services/Blockchain/HR.Blockchain.Domain/HR.Blockchain.Domain.csproj", "src/Services/Blockchain/HR.Blockchain.Domain/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "src/Shared/HR.Shared.Infrastructure/"]

RUN dotnet restore "./src/Services/Blockchain/HR.Blockchain.API/HR.Blockchain.API.csproj"
COPY . .
WORKDIR "/src/src/Services/Blockchain/HR.Blockchain.API"
RUN dotnet build "./HR.Blockchain.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./HR.Blockchain.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.Blockchain.API.dll"]
