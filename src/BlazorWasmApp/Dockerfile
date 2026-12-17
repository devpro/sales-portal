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

FROM registry.suse.com/suse/nginx:1.27 AS nginx

FROM registry.suse.com/bci/dotnet-sdk:10.0 AS nginx-binary
COPY --from=nginx /usr/sbin/nginx /usr/sbin/nginx
# lets nginx listen on port 80 without root, because the Helm chart expects this port
RUN zypper -n install libcap-progs \
    && zypper clean --all \
    && setcap cap_net_bind_service=+ep /usr/sbin/nginx

FROM nginx AS final
WORKDIR /usr/share/nginx/html
COPY --from=publish /app/publish/wwwroot .
COPY --from=nginx-binary /usr/sbin/nginx /usr/sbin/nginx
COPY .docker/nginx.conf /etc/nginx/nginx.conf
USER nginx
EXPOSE 80
# names the configuration file, because the entrypoint of the image otherwise replaces it when the user is not root
CMD ["nginx", "-c", "/etc/nginx/nginx.conf", "-g", "daemon off;"]
