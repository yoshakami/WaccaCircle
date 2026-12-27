#!/bin/bash
# Sandbox build wrapper.
# The container has no System-V named-mutex support, so NuGet's first-time-use
# "NuGet-Migrations" mutex throws IOException and kills `restore`.
# Workaround: point the CLI home at a writable dir and skip first-time-use config.
export DOTNET_NOLOGO=1
export DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1
export DOTNET_ROOT=/home/yoshi/.dotnet
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export DOTNET_CLI_HOME=/tmp/dotnthome
export HOME=/tmp/dotnthome
export NUGET_PACKAGES=/tmp/dotnthome/.nuget/packages
# NuGet's first-time-use "NuGet-Migrations" step creates a *named* System-V
# mutex, which this container cannot open (ENOENT -> IOException) and which
# aborts every command before MSBuild even starts.
# The sentinel that gates that whole code path is:
#   $DOTNET_CLI_HOME/.dotnet/.firsttimeuse-{noecho|echo}
# Dropping one there makes ConfigureDotNetForFirstTimeUse() return early.
mkdir -p "$DOTNET_CLI_HOME/.dotnet"
touch "$DOTNET_CLI_HOME/.dotnet/.firsttimeuse-noecho"
# The sandbox forces HOME=/tmp/dotnet_cli, where the SDK's first-use sentinel
# files exist but the "NuGet-Migrations" named mutex cannot be opened
# (ENOENT -> IOException) -> every CLI command dies before MSBuild starts.
# Trick: run the raw MSBuild entrypoint (MSBuild.dll) instead of the `build`
# verb host, which skips ConfigureDotNetForFirstTimeUse() entirely.
exec /home/yoshi/.dotnet/dotnet /home/yoshi/.dotnet/sdk/8.0.428/MSBuild.dll "$@"
