FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY dotnet-tools.json global.json ./
RUN dotnet tool restore

COPY src/ShootsNLadders.Core/ShootsNLadders.Core.csproj src/ShootsNLadders.Core/
COPY src/ShootsNLadders.Infrastructure/ShootsNLadders.Infrastructure.csproj src/ShootsNLadders.Infrastructure/
COPY src/ShootsNLadders.Api/ShootsNLadders.Api.csproj src/ShootsNLadders.Api/
RUN dotnet restore src/ShootsNLadders.Api --runtime linux-x64

COPY src/ src/
RUN dotnet publish src/ShootsNLadders.Api --configuration Release --runtime linux-x64 --self-contained false --no-restore --output /app
RUN dotnet ef migrations bundle --project src/ShootsNLadders.Infrastructure --startup-project src/ShootsNLadders.Api \
    --configuration Release --target-runtime linux-x64 --self-contained --output /app/efbundle
RUN mkdir /data

FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled-extra
WORKDIR /app
COPY --from=build /app .
COPY --from=build --chown=$APP_UID:$APP_UID /data /data
EXPOSE 8080
ENTRYPOINT ["dotnet", "ShootsNLadders.Api.dll"]
