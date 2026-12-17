# sales-portal: agent context

Guidance for coding agents working in this repository.

## Project overview

Sales Portal manages sales activity: customers and opportunities.
It is .NET 10 / C#, shipped as three container images and installed with a Helm chart from `devpro/helm-charts`.

Project                   | Role
--------------------------|----------------------------------------------------------------------------
`src/BlazorWasmApp`       | Blazor WebAssembly UI, served by nginx, which calls the CRM Adapter
`src/CrmAdapterWebApi`    | REST API between the UI and the CRM, which signs users in, stores them in MongoDB and calls the CRM Data API over HTTP
`src/CrmDataWebApi`       | REST API storing the CRM data in MongoDB
`src/SalesDomain`         | DTOs shared by the UI and both APIs
`src/Common.*`            | Reusable ASP.NET Core, MongoDB and data model building blocks
`test/*.IntegrationTests` | Tests of the CRM Data API against a real MongoDB
`test/*.UnitTests`        | Tests of the UI and of the CRM Adapter, which need no service
`test/*.PlaywrightTests`  | End-to-end tests: a browser drives the UI and both APIs, against a real MongoDB

## Working rules

- **Every command runs in the foreground, and the agent waits for it.**
  No background command, no subagent, no fork, no parallel task, even for a long command, research or a read-only investigation.
- **The machine is left as it was found, apart from the intended changes.**
  What a check creates, a container, a process, a worktree, a scratch file, is removed whether it passes or fails.
- Linters are never run by an agent, and never imitated by hand: no `markdownlint`, no `yamllint`, no rewrapping a paragraph so a tool is quieter.
  The pipeline runs them, and the owner decides about every finding.
  Test commands are not linters.
  `dotnet format --verify-no-changes --severity warn`, which CI runs on the C# code, is a check and may be run.
- `neatmd` is a formatter, not a linter.
  If installed, as the npm package or in `~/repos/neatmd` (`node ~/repos/neatmd/bin/cli.js`), it runs with `--check` on every changed Markdown file,
  and each change it proposes is read: a right one is kept, a wrong one is reported as a neatmd issue instead of applied.
- Preserve existing comments and formatting when editing a file.
- If installed, the IstarCI daemon runs the pipeline on every commit by itself, so an agent never starts a run.
  `istarci wait` waits for the run of `HEAD` and prints the log of each job that failed, and the `pre-push` hook gates a push on it.
- Test before code when applicable: a regression test is seen failing for the stated reason before the fix.
- Commit only when asked, and **never push**.
  A commit goes on the current branch, and a feature branch is created only when a commit is asked for and the checkout is on `main`.
  A commit never names the agent (Claude, for example), so it has no `Co-Authored-By` line for it.
  Its first line is short and sums up the change, then an empty line, then the details.
- Shell scripts are `snake_case` and committed with the executable bit (`git update-index --chmod=+x`).
- Headers stay: short documentation still has sections.
- Documentation is as short as possible.

## Hard rules

- **A third-party container image is never run on this workstation.**
  No `docker run` and no `docker pull` of an image not published by Docker or by GitHub, scanners, linters and helper images included.
  A tool is installed as a local binary, and a tool with no local install path is left unwired and reported, never run from an image as a workaround.
  The images the repository already names, in `.istarci.yml`, a compose file or a task, were chosen by the owner and are the only exception.
- **Only GitHub Actions published by `github` or `docker` are used in workflows.**
  The reusable workflows and actions of `devpro/github-workflow-parts` are also allowed.
- **A tool is downloaded from its official release, and its SHA256 checksum is verified.**
  This holds for a workflow, a pipeline, a script and a Dockerfile, for every tool that no package manager of the runner or the image provides.
  An action outside the catalog becomes such an explicit download.
- **The tooling is bash and Node.js only.**
  A helper or a script is never written in Python.

## Writing style

Applies to Markdown, code comments, commit messages, command output, input descriptions, error messages and prose in scripts.

- **Natural, simple English, in the style of ASD-STE100.**
  Short sentences in the active voice, with common words.
- **A comment says why, not what, and the why is timeless.**
  The code says what it does.
  A comment records only what cannot be read off it: the failure it prevents, the constraint that made the obvious shape wrong, the alternative rejected and why.
  Never "used to", never "this replaced": a comment is not a conversation log.
- **A code comment starts with a verb and lower case, without a full stop when it is a single sentence.**
  "sets X for Y", "uses X, because Y", "does X, so that Y".
  Not "Read by X as Y, the Z being W".
- **One thought per line.**
  Every sentence starts on its own line, and a long one breaks at a clause boundary (after a comma, before "and" or "so"), never mid-clause.
  Lines follow `.editorconfig`: at most 180 characters, and 240 in Markdown.
- **No em dash, no en dash, nor a spaced hyphen standing in for one.**
  A colon, a comma, or a full stop.
- **No second person.**
  "The working tree", not "your working tree"; `<token>`, not `<your-token>`.
- Conventions are the repository's: a report states what the repository does, not what the reader asked for.
- `ini` is the fence language for `.properties` blocks, and `>` marks UI navigation, for example **Settings > General**.

## Conventions

- NuGet versions are managed centrally in `Directory.Packages.props`: `PackageReference` entries in csproj files have no `Version` attribute.
- A Dockerfile copies `Directory.*.props` before `dotnet restore`, which fails without the central versions.
- No package with a license issue: Mapperly maps, never AutoMapper; AwesomeAssertions asserts, never FluentAssertions.
- Tests use xunit v3 on the Microsoft Testing Platform (`global.json`), so a single test runs with `dotnet test --filter-method "*CustomerResourceTest*"`.
- A component of the web app is tested with bUnit, against the fake API of `test/BlazorWasmApp.UnitTests/Testing`.
- The integration tests write to the `crm_data_integrationtests` database only, and each test removes what it creates.
- The end-to-end tests skip unless `E2E_ENABLED=true`, and write to the `crm_data_e2e` database only.
  A page object in `Pages/` holds the locators and the actions of a page, by role and label first, and a test in `Smoke/` holds no locator.
  A test registers its cleanup with `TrackCleanup` before it creates an item.
- A log line is a `[LoggerMessage]` method.
- An accepted Sonar finding is an exclusion in `SonarQube.Analysis.xml`, with its reason.
- C# style is enforced by `.editorconfig`.
- Markdown and YAML are linted in CI (`.markdownlint-cli2.yaml`, `.yamllint.yaml`).
- The GitHub workflows pin `devpro/github-workflow-parts` to one commit of its `main` branch, the same in every job.
- Target platform is Linux, including WSL2, and `bash`.

## Commands

```bash
dotnet build
dotnet test   # requires MongoDB on localhost:27017
E2E_ENABLED=true dotnet test   # every suite, after scripts/prepare_e2e.sh installed the browser

dotnet run --project src/CrmDataWebApi      # http://localhost:5157
dotnet run --project src/CrmAdapterWebApi   # http://localhost:5261
dotnet run --project src/BlazorWasmApp      # http://localhost:5268
```

The full stack runs with `docker compose up`, as [CONTRIBUTING.md](CONTRIBUTING.md) describes.

## Continuous integration

IstarCI runs the GitHub Actions pipeline locally on every commit, so CI is checked without a push.

- `istarci wait` waits for the run of `HEAD` and exits with its result, printing the log of each failed job.
- `istarci status` shows the last run, `istarci logs` its logs and `istarci posture` the security findings.
