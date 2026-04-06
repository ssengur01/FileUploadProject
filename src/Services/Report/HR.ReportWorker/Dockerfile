FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files and restore
COPY ["src/Services/Report/HR.ReportWorker/HR.ReportWorker.csproj", "Services/Report/HR.ReportWorker/"]
COPY ["src/Shared/HR.Shared.Infrastructure/HR.Shared.Infrastructure.csproj", "Shared/HR.Shared.Infrastructure/"]
COPY ["src/Shared/HR.Shared.Core/HR.Shared.Core.csproj", "Shared/HR.Shared.Core/"]
COPY ["src/Shared/HR.Shared.Contracts/HR.Shared.Contracts.csproj", "Shared/HR.Shared.Contracts/"]
COPY ["src/Services/FileUpload/HR.FileUpload.Infrastructure/HR.FileUpload.Infrastructure.csproj", "Services/FileUpload/HR.FileUpload.Infrastructure/"]
COPY ["src/Services/FileUpload/HR.FileUpload.Domain/HR.FileUpload.Domain.csproj", "Services/FileUpload/HR.FileUpload.Domain/"]
COPY ["src/Services/User/HR.User.Infrastructure/HR.User.Infrastructure.csproj", "Services/User/HR.User.Infrastructure/"]
COPY ["src/Services/User/HR.User.Domain/HR.User.Domain.csproj", "Services/User/HR.User.Domain/"]

RUN dotnet restore "Services/Report/HR.ReportWorker/HR.ReportWorker.csproj"

# Copy everything else and build
COPY src/ .
WORKDIR "/src/Services/Report/HR.ReportWorker"
RUN dotnet build "HR.ReportWorker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "HR.ReportWorker.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "HR.ReportWorker.dll"]
