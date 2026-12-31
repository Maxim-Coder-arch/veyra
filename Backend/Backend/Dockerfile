FROM mcr.microsoft.com/dotnet/sdk:9.0-bookworm-slim AS restore
WORKDIR /src
COPY Backend.csproj ./
RUN dotnet restore Backend.csproj

FROM restore AS build
COPY . .
RUN dotnet build Backend.csproj -c Release --no-restore -p:UseAppHost=false

FROM build AS publish
RUN dotnet publish Backend.csproj -c Release --no-build -p:UseAppHost=false -o /out

FROM mcr.microsoft.com/dotnet/aspnet:9.0-bookworm-slim AS runtime
RUN apt-get update && apt-get install -y --no-install-recommends ffmpeg ca-certificates \
    && rm -rf /var/lib/apt/lists/* \
    && ffprobe -version && ffmpeg -version \
    && ffmpeg -hide_banner -encoders > /tmp/encoders \
    && grep -w libx264 /tmp/encoders && grep -w aac /tmp/encoders \
    && grep -w mjpeg /tmp/encoders && rm /tmp/encoders
WORKDIR /app
COPY --from=publish /out/ ./
ENV ASPNETCORE_ENVIRONMENT=Production ASPNETCORE_HTTP_PORTS=8080 TMPDIR=/tmp
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Backend.dll"]
