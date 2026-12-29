FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/PolicyGuard.Domain/PolicyGuard.Domain.csproj src/PolicyGuard.Domain/
COPY src/PolicyGuard.Application/PolicyGuard.Application.csproj src/PolicyGuard.Application/
COPY src/PolicyGuard.Infrastructure/PolicyGuard.Infrastructure.csproj src/PolicyGuard.Infrastructure/
COPY src/PolicyGuard.Web/PolicyGuard.Web.csproj src/PolicyGuard.Web/
RUN dotnet restore src/PolicyGuard.Web/PolicyGuard.Web.csproj

COPY src/ ./src/
RUN dotnet publish src/PolicyGuard.Web/PolicyGuard.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
RUN mkdir -p /app/App_Data/documents
EXPOSE 8080
ENTRYPOINT ["dotnet", "PolicyGuard.Web.dll"]
