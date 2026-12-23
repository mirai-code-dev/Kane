# Três imagens a partir do mesmo build: api, worker e migrate (bundle do EF, roda e sai).
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props dotnet-tools.json Kane.slnx ./
COPY src ./src
RUN dotnet publish src/Kane.Api -c Release -o /out/api
RUN dotnet publish src/Kane.Worker -c Release -o /out/worker
RUN dotnet tool restore \
    && dotnet ef migrations bundle --project src/Kane.Database --startup-project src/Kane.Database \
       --self-contained -r linux-x64 -o /out/migrate/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /out/api .
USER $APP_UID
ENTRYPOINT ["dotnet", "Kane.Api.dll"]

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS worker
WORKDIR /app
COPY --from=build /out/worker .
USER $APP_UID
ENTRYPOINT ["dotnet", "Kane.Worker.dll"]

FROM mcr.microsoft.com/dotnet/runtime-deps:10.0 AS migrate
WORKDIR /app
COPY --from=build /out/migrate/efbundle .
USER $APP_UID
ENTRYPOINT ["./efbundle"]
