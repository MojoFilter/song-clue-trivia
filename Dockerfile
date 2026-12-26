FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore only the web project graph so container builds don't need Aspire AppHost tooling.
COPY SongClue.slnx ./
COPY src/SongClue.Core/SongClue.Core.csproj src/SongClue.Core/
COPY src/SongClue.ServiceDefaults/SongClue.ServiceDefaults.csproj src/SongClue.ServiceDefaults/
COPY src/SongClue.Web/SongClue.Web.csproj src/SongClue.Web/
RUN dotnet restore src/SongClue.Web/SongClue.Web.csproj

COPY src/ src/
RUN dotnet publish src/SongClue.Web/SongClue.Web.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SongClue.Web.dll"]
