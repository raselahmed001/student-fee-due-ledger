FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY backend/src/StudentFeeLedger.Api/*.csproj backend/src/StudentFeeLedger.Api/
COPY backend/src/StudentFeeLedger.Application/*.csproj backend/src/StudentFeeLedger.Application/
COPY backend/src/StudentFeeLedger.Domain/*.csproj backend/src/StudentFeeLedger.Domain/
COPY backend/src/StudentFeeLedger.Infrastructure/*.csproj backend/src/StudentFeeLedger.Infrastructure/
RUN dotnet restore backend/src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj
COPY backend/src/ backend/src/
RUN dotnet publish backend/src/StudentFeeLedger.Api/StudentFeeLedger.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "StudentFeeLedger.Api.dll"]
