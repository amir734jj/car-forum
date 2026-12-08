FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute-aot AS restore
WORKDIR /src
COPY car-forum.slnx .
COPY Shared/Shared.csproj Shared/
COPY Models/Models.csproj Models/
COPY Migrations/Migrations.csproj Migrations/
COPY Logic/Logic.csproj Logic/
COPY Data/Data.csproj Data/
COPY Api/Api.csproj Api/
COPY UI/UI.csproj UI/
RUN dotnet restore car-forum.slnx

FROM restore AS build
COPY . .
RUN dotnet publish UI/UI.csproj \
    -c Release \
    --no-restore \
    -o /out/client \
    && dotnet publish Api/Api.csproj \
    -c Release \
    --no-restore \
    -r linux-x64 \
    --self-contained true \
    -p:PublishAot=true \
    -o /out/api

FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-resolute-chiseled-extra AS final
WORKDIR /app
COPY --from=build /out/api ./
COPY --from=build /out/client/wwwroot ./wwwroot/
USER app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["./Api"]
