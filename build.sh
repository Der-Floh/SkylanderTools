#!/usr/bin/env bash

set -eo pipefail
SCRIPT_DIR=$(cd "$( dirname "${BASH_SOURCE[0]}" )" && pwd)

BUILD_PROJECT_FILE="$SCRIPT_DIR/build/_build.csproj"

export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_NOLOGO=1
export DOTNET_ROLL_FORWARD="Major"
export NUKE_TELEMETRY_OPTOUT=1

# /nodeReuse:false /p:UseSharedCompilation=false avoid a lingering MSBuild worker holding a file
# lock on this OneDrive-synced repo - the same class of issue as the GenerateAvaloniaResourcesTask
# IOExceptions the -m:1 fix in Build.cs works around for the actual app builds.
dotnet build "$BUILD_PROJECT_FILE" /nodeReuse:false /p:UseSharedCompilation=false -nologo -clp:NoSummary
dotnet run --project "$BUILD_PROJECT_FILE" --no-build -- "$@"
