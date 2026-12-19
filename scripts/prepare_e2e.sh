#!/usr/bin/env bash
# installs the browser of the end-to-end tests from the restored package,
# because the playwright.ps1 script exists only after a build, and Sonar does not analyze code built before its scanner starts
set -euo pipefail

cd "$(dirname "$0")/.."

version="$(sed -nE 's/.*Include="Microsoft\.Playwright" Version="([^"]+)".*/\1/p' Directory.Packages.props)"
playwright="${NUGET_PACKAGES:-$HOME/.nuget/packages}/microsoft.playwright/${version}/.playwright"
# keeps the browsers of the other Playwright versions, which the installer otherwise removes from the shared cache
export PLAYWRIGHT_SKIP_BROWSER_GC=1
"${playwright}/node/linux-x64/node" "${playwright}/package/cli.js" install --only-shell chromium
