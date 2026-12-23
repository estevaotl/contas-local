FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT=src/ContasLocal.Api/ContasLocal.Api.csproj
WORKDIR /src
COPY backend/ ./backend/
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked dotnet restore "backend/${PROJECT}"
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked dotnet publish "backend/${PROJECT}" -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0
COPY --from=build /out ./
ENTRYPOINT ["dotnet"]
CMD ["ContasLocal.Api.dll"]
