# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/Services/FileUpload/HR.FileUpload.API/HR.FileUpload.API.csproj", "src/Services/FileUpload/HR.FileUpload.API/"]
COPY ["src/Services/FileUpload/HR.FileUpload.Application/HR.FileUpload.Application.csproj", "src/Services/FileUpload/HR.FileUpload.Application/"]
COPY ["src/Services/FileUpload/HR.FileUpload.Domain/HR.FileUpload.Domain.csproj", "src/Services/FileUpload/HR.FileUpload.Domain/"]
COPY ["src/Services/FileUpload/HR.FileUpload.Infrastructure/HR.FileUpload.Infrastructure.csproj", "src/Services/FileUpload/HR.FileUpload.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "src/Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "src/Shared/HR.Shared.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Messaging/HR.Shared.Messaging.csproj", "src/Shared/HR.Shared.Messaging/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "src/Shared/HR.Shared.Contracts/"]

RUN dotnet restore "src/Services/FileUpload/HR.FileUpload.API/HR.FileUpload.API.csproj"

# Copy everything else and build
COPY . .
WORKDIR "/src/src/Services/FileUpload/HR.FileUpload.API"
RUN dotnet build "HR.FileUpload.API.csproj" -c Release -o /app/build

# Publish Stage
FROM build AS publish
RUN dotnet publish "HR.FileUpload.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.FileUpload.API.dll"]
