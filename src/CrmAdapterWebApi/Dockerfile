FROM registry.suse.com/bci/dotnet-aspnet:10.0 AS base
# installs .NET 10.0.16, because the base image ships 10.0.15, which has known vulnerabilities
RUN zypper -n install \
    "aspnetcore-runtime-10.0>=10.0.16" \
    "dotnet-runtime-10.0>=10.0.16" \
    "dotnet-hostfxr-10.0>=10.0.16" \
    "dotnet-runtime-deps-10.0>=10.0.16" \
    "dotnet-host<11" \
    && zypper clean --all
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM registry.suse.com/bci/dotnet-sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ./Directory.*.props .
COPY ["src/", "./"]
RUN dotnet restore "CrmAdapterWebApi/CrmAdapterWebApi.csproj"
COPY . .
WORKDIR "/src/CrmAdapterWebApi"
RUN dotnet build "CrmAdapterWebApi.csproj" -c "$BUILD_CONFIGURATION" -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "CrmAdapterWebApi.csproj" -c "$BUILD_CONFIGURATION" -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Devpro.SalesPortal.CrmAdapterWebApi.dll"]
