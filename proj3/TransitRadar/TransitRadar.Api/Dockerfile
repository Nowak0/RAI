FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY TransitRadar.sln ./
COPY TransitRadar.Domain/TransitRadar.Domain.csproj TransitRadar.Domain/
COPY TransitRadar.Application/TransitRadar.Application.csproj TransitRadar.Application/
COPY TransitRadar.Infrastructure/TransitRadar.Infrastructure.csproj TransitRadar.Infrastructure/
COPY TransitRadar.Api/TransitRadar.Api.csproj TransitRadar.Api/
RUN dotnet restore TransitRadar.Api/TransitRadar.Api.csproj

COPY TransitRadar.Domain/ TransitRadar.Domain/
COPY TransitRadar.Application/ TransitRadar.Application/
COPY TransitRadar.Infrastructure/ TransitRadar.Infrastructure/
COPY TransitRadar.Api/ TransitRadar.Api/
RUN dotnet publish TransitRadar.Api/TransitRadar.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
RUN mkdir -p /data/cache && chown -R app:app /data
COPY --from=build /app/publish .
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    ConnectionStrings__TransitRadar="Data Source=/data/transitradar.db" \
    Ztm__StopsFileCachePath=/data/cache/stops.json
EXPOSE 8080
VOLUME ["/data"]
ENTRYPOINT ["dotnet", "TransitRadar.Api.dll"]
