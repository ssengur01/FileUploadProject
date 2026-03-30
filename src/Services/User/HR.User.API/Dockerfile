# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy everything and restore
COPY . .
RUN dotnet restore "src/Services/User/HR.User.API/HR.User.API.csproj"

# Build and Publish
WORKDIR "/src/src/Services/User/HR.User.API"
RUN dotnet publish "HR.User.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
EXPOSE 8082
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "HR.User.API.dll"]
