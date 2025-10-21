FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["src/PagueVeloz.WebApi/PagueVeloz.WebApi.csproj", "src/PagueVeloz.WebApi/"]
COPY ["src/PagueVeloz.Application/PagueVeloz.Application.csproj", "src/PagueVeloz.Application/"]
COPY ["src/PagueVeloz.Domain/PagueVeloz.Domain.csproj", "src/PagueVeloz.Domain/"]
COPY ["src/PagueVeloz.Infrastructure/PagueVeloz.Infrastructure.csproj", "src/PagueVeloz.Infrastructure/"]

RUN dotnet restore "src/PagueVeloz.WebApi/PagueVeloz.WebApi.csproj"

COPY . .
WORKDIR "/src/src/PagueVeloz.WebApi"
RUN dotnet build "PagueVeloz.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "PagueVeloz.WebApi.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "PagueVeloz.WebApi.dll"]
