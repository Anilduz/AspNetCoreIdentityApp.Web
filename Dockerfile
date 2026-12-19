# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer is cached between code changes.
COPY src/AspNetCoreIdentityApp.Core/AspNetCoreIdentityApp.Core.csproj src/AspNetCoreIdentityApp.Core/
COPY src/AspNetCoreIdentityApp.Repository/AspNetCoreIdentityApp.Repository.csproj src/AspNetCoreIdentityApp.Repository/
COPY src/AspNetCoreIdentityApp.Service/AspNetCoreIdentityApp.Service.csproj src/AspNetCoreIdentityApp.Service/
COPY src/AspNetCoreIdentityApp.Web/AspNetCoreIdentityApp.Web.csproj src/AspNetCoreIdentityApp.Web/
RUN dotnet restore src/AspNetCoreIdentityApp.Web/AspNetCoreIdentityApp.Web.csproj

COPY src/ src/
RUN dotnet publish src/AspNetCoreIdentityApp.Web/AspNetCoreIdentityApp.Web.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

# Folders the app writes to: uploaded profile pictures and development e-mails.
RUN mkdir -p /app/mail-pickup /app/wwwroot/UserPictures \
    && chown -R $APP_UID /app/mail-pickup /app/wwwroot/UserPictures
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "AspNetCoreIdentityApp.Web.dll"]
