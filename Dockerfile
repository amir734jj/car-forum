FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute-aot AS build
WORKDIR /src
COPY . .
RUN dotnet publish UI/UI.csproj \
    -c Release \
    -o /out/client

RUN dotnet publish Api/Api.csproj \
    -c Release \
    -r linux-x64 \
    --self-contained true \
    -p:PublishAot=true \
    -o /out/api

FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute AS final
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl
WORKDIR /app
COPY --from=build /out/api ./
COPY --from=build /out/client/wwwroot ./wwwroot/
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 \
    CMD ["curl", "--fail", "--silent", "--show-error", "--noproxy", "*", "--max-time", "3", "http://127.0.0.1:8080/health"]
ENTRYPOINT ["./Api"]
