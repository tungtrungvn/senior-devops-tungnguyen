FROM mcr.microsoft.com/dotnet/sdk:8.0-alpine@sha256:4f4992f8f302150e4adb5e78c324731e968493a30c0638985ba29cb42a858cd6 AS build
WORKDIR /src
COPY app/src/JtlDemo.Shared/JtlDemo.Abstractions/*.csproj JtlDemo.Shared/JtlDemo.Abstractions/
COPY app/src/JtlDemo.Shared/JtlDemo.Rest.Server/*.csproj JtlDemo.Shared/JtlDemo.Rest.Server/
COPY app/src/JtlDemo.Linux/JtlDemo.Rest.Host.Linux/*.csproj JtlDemo.Linux/JtlDemo.Rest.Host.Linux/
WORKDIR /src/JtlDemo.Linux/JtlDemo.Rest.Host.Linux
RUN dotnet restore

COPY app/src/ /src/
RUN dotnet publish -c Release --no-restore -p:UseAppHost=false -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine@sha256:862a092806bace0c5219879fdbc42da770ac4975a35499ecadc9ede79a21d244
WORKDIR /app
COPY --from=build /publish/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
HEALTHCHECK --interval=10s --timeout=3s --start-period=5s --retries=3 \
    CMD ["wget", "-q", "-Y", "off", "-O", "/dev/null", "http://127.0.0.1:8080/healthz"]
ENTRYPOINT ["dotnet", "JtlDemo.Rest.Host.Linux.dll"]
