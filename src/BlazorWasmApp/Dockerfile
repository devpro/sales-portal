FROM registry.suse.com/bci/dotnet-sdk:10.0 AS build
WORKDIR /src
COPY ./Directory.*.props .
COPY ["src/", "./"]
RUN dotnet restore BlazorWasmApp/BlazorWasmApp.csproj
COPY . .
WORKDIR "/src/BlazorWasmApp"
RUN dotnet build BlazorWasmApp.csproj -c Release -o /app/build

FROM build AS publish
RUN dotnet publish BlazorWasmApp.csproj -c Release -o /app/publish

FROM registry.suse.com/suse/nginx:1.27 AS final
WORKDIR /usr/share/nginx/html
COPY --from=publish /app/publish/wwwroot .
COPY .docker/nginx.conf /etc/nginx/nginx.conf
USER nginx
EXPOSE 8080
# names the configuration file, because the entrypoint of the image otherwise replaces it when the user is not root
CMD ["nginx", "-c", "/etc/nginx/nginx.conf", "-g", "daemon off;"]
