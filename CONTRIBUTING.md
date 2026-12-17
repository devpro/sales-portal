# Contributing guide

## Local development

[.NET SDK](https://dotnet.microsoft.com/en-us/download) is required to run the code.

Make sure to generate and trust the local certificates for HTTPS debugging:

```bash
dotnet dev-certs https
```

💡 Examples are made with Docker CLI and expect a running container engine, which can be available with Docker Desktop or Rancher Desktop on developer workstations

### All-in-one

All the definitions are written in the `compose.yaml` file at the root of the repository, which is used to run the commands:

```bash
# builds the images
docker compose build

# manages containers
docker compose <up|start|stop|down>
```

Open [localhost:9001](http://localhost:9001/) in a browser.

### Individual validation

#### Sales Portal WebAssembly image

Create an image with `docker build . -t salesportalwasmapp -f src/BlazorWasmApp/Dockerfile`.

Runs the image with `docker run -it --rm -p 9001:8080 -e ASPNETCORE_ENVIRONMENT=Development salesportalwasmapp`.

Open [localhost:9001](http://localhost:9001/) in a browser.

#### CRM Adapter Web API image

Create an image with `docker build . -t crmadapterwebapi -f src/CrmAdapterWebApi/Dockerfile`.

Runs the image with `docker run -it --rm -p 9002:8080 -e ASPNETCORE_ENVIRONMENT=Development crmadapterwebapi`.

Open [localhost:9002/swagger](http://localhost:9002/swagger) in a browser.

#### CRM Data Web API image

Create an image with `docker build . -t crmdatawebapi -f src/CrmDataWebApi/Dockerfile`.

Runs the image with `docker run -it --rm -p 9003:8080 -e ASPNETCORE_ENVIRONMENT=Development crmdatawebapi`.

Open [localhost:9003/swagger](http://localhost:9003/swagger) in a browser.

### Tests

The integration and end-to-end tests need MongoDB on `localhost:27017`:

```bash
docker run --name mongodb -d -p 27017:27017 mongo:9.0
dotnet test
```

The end-to-end tests drive a browser with Playwright, and skip unless they are enabled:

```bash
scripts/prepare_e2e.sh
E2E_ENABLED=true dotnet test
```

Variable        | Default | Role
----------------|---------|----------------------------------------
`E2E_ENABLED`   | `false` | Main switch
`E2E_HEADLESS`  | `true`  | `false` shows the browser
`E2E_SLOWMO_MS` | `0`     | Delay before each action of the browser

A failed test writes a screenshot and a trace to `test/BlazorWasmApp.PlaywrightTests/bin/Debug/net10.0/e2e-diagnostics`.

### Debug

Use Chrome to be able to debug the Blazor WebAssembly application (breakpoints are not hit in Firefox).
In Visual Studio 2022, click on the Run menu (displaying http for example) and select Chrome as browser.

## Next

- Integrate with [SuiteCRM](https://github.com/salesagility/SuiteCRM) ([Bitnami's Helm chart](https://github.com/bitnami/charts/tree/main/bitnami/suitecrm/#installing-the-chart)).

## Design

### .NET librairies

- [jbogard/MongoDB.Driver.Core.Extensions.DiagnosticSources](https://github.com/jbogard/MongoDB.Driver.Core.Extensions.DiagnosticSources)

## Run the pipeline locally

[IstarCI](https://github.com/devpro/istarci) runs the GitHub Actions pipeline in Docker before the push.
`istarci add` and `istarci install-hook` set it up for this repository.
