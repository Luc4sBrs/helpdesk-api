# Build stage
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY HelpDesk.sln ./
COPY src/HelpDesk.Api/HelpDesk.Api.csproj ./src/HelpDesk.Api/
RUN dotnet restore ./src/HelpDesk.Api/HelpDesk.Api.csproj

COPY src/ ./src/
RUN dotnet publish ./src/HelpDesk.Api/HelpDesk.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "HelpDesk.Api.dll"]
