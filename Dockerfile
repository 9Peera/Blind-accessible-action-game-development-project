# Silent City online server.
#   docker build -t silentcity-server .
#   docker run -d --restart unless-stopped -p 27015:27015 -v silentcity-save:/save silentcity-server
# The weekly survival leaderboards live in /save (keep it on a volume so they survive updates).
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/SilentCity.Core/ src/SilentCity.Core/
COPY src/SilentCity.Server/ src/SilentCity.Server/
COPY data/ data/
RUN dotnet publish src/SilentCity.Server -c Release -o /app

FROM mcr.microsoft.com/dotnet/runtime:8.0
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /save && chown app /save
ENV SILENTCITY_SAVE=/save
VOLUME /save
EXPOSE 27015/tcp
USER app
ENTRYPOINT ["dotnet", "SilentCityServer.dll"]
