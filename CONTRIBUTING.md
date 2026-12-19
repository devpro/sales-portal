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

### User access

The CRM Adapter stores the users in MongoDB and creates the first admin at start, when no admin exists.
`compose.yaml` and the launch settings sign in with `admin@localhost.test` and `local-admin-password`, for local development only.
An admin invites the other users from the **Users** page, and sends them the link, which works once and expires after 72 hours.
After 5 failed sign-ins in a row, an account is locked for 15 minutes, and a password reset ends the lock.
The CRM Data API accepts only the calls that carry its key in the `X-Api-Key` header, and the CRM Adapter sends it.

Setting                           | Role
----------------------------------|-----------------------------------------------------
`Access__InitialAdmin__Email`     | Email of the first admin
`Access__InitialAdmin__Password`  | Password of the first admin, at least 12 characters
`Access__AnonymousCallsPerMinute` | Limit of the sign-in and link calls, for all clients
`MongoDb__DatabaseName`           | Database of the users, `crm_access_dev` by default
`CrmDataWebApi__ApiKey`           | Key the CRM Adapter sends to the CRM Data API
`Authentication__ApiKey`          | Key the CRM Data API expects, the same value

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

Runs the image with `docker run -it --rm -p 9003:8080 -e ASPNETCORE_ENVIRONMENT=Development -e Authentication__ApiKey=local-crm-data-api-key crmdatawebapi`.
A call to the API sends the same key in the `X-Api-Key` header.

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
