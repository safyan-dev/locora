FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/Directory.Build.props backend/Directory.Packages.props backend/global.json backend/
COPY .editorconfig ./
COPY backend/shared/Locora.SharedKernel/ backend/shared/Locora.SharedKernel/
COPY backend/services/Identity/ backend/services/Identity/

RUN dotnet restore backend/services/Identity/Locora.Identity.API/Locora.Identity.API.csproj
RUN dotnet publish backend/services/Identity/Locora.Identity.API/Locora.Identity.API.csproj \
    -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Locora.Identity.API.dll"]
