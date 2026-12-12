FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine-aot AS build
WORKDIR /src
COPY . .

RUN apk add --no-cache python3
RUN ln -sf /usr/bin/python3 /usr/bin/python
RUN dotnet workload install wasm-tools

RUN dotnet publish UI/UI.csproj \
    -c Release \
    -p:DebugSymbols=false \
    -p:DebugType=None \
    -o /out/client

RUN dotnet publish Api/Api.csproj \
    -c Release \
    -r linux-musl-x64 \
    --self-contained true \
    -p:PublishAot=true \
    -p:DebugSymbols=false \
    -p:DebugType=None \
    -p:StripSymbols=true \
    -o /out/api

FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-alpine-extra AS final
WORKDIR /app
COPY --from=build /out/api ./
COPY --from=build /out/client/wwwroot ./wwwroot/
RUN mkdir -p /app/data/vehicle-photos && chown -R app:app /app/data
USER app
ENV ASPNETCORE_URLS=http://+:8080
ENV PHOTO_CACHE_PATH=/app/data/vehicle-photos
VOLUME ["/app/data"]
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=60s --retries=3 \
    CMD ["wget", "-O", "/dev/null", "-Y", "off", "-T", "3", "http://127.0.0.1:8080/health"]
ENTRYPOINT ["./Api"]
