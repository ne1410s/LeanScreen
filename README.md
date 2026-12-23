# LeanScreen

[![Coverage Status](https://coveralls.io/repos/github/ne1410s/LeanScreen/badge.svg?branch=main)](https://coveralls.io/github/ne1410s/LeanScreen?branch=main)

[![Codacy Badge](https://app.codacy.com/project/badge/Grade/d229dd8acd714205a1473f7406f46a28)](https://app.codacy.com/gh/ne1410s/LeanScreen/dashboard)

[![Mutation testing badge](https://img.shields.io/endpoint?style=flat&url=https%3A%2F%2Fbadge-api.stryker-mutator.io%2Fgithub.com%2Fne1410s%2FLeanScreen%2Fmain)](https://dashboard.stryker-mutator.io/reports/github.com/ne1410s/LeanScreen/main)

## Overview
Provides a set of tools for working with multimedia. Some key features:
- Extract video data and stills, directly from stream with managed .NET code!
- Compiling a collection of stills into a single file
- Some basic media organisation capability

The **Extensions** package provides default implementation for video and image handling (ffmpeg and SkiaSharp respectively).
However the abstractions package is designed so that you can roll your own if you so choose.

The extensions are exposed to the command line in the form of a Cli tool named `leanctl`.
(NB: This tool is currently not published anywhere, and needs to be built from source - see the `dotnet publish ...` commands below for reference).

## Binaries
The calling assembly needs to have ffmpeg binaries available.
The x64 versions for the appropriate ffmpeg version are provided for windows in the Rendering.Ffmpeg project.

In the case of linux, ffmpeg (v8.x) can be installed on Ubuntu 26.04, this can be achieved via:

`sudo apt install ffmpeg`

In the case of windows, the dlls were obtained from here: https://www.gyan.dev/ffmpeg/builds/

In either case, the assembly looks for ffmpeg binaries at runtime. By default, it will be in "ffmpeg" folder, relative to your invocation path.
To provide control, you can set the environment variable, `FFMPEG_BINARIES_PATH` to an absolute path to override this.
In Ubuntu 26.04, these could be seen in **/usr/lib/x86_64-linux-gnu** after ffmpeg was installed.

## Further Notes
### Handy Commandies
```powershell
# Restore tools
dotnet tool restore

# General clean up
rd -r **/bin/; rd -r **/obj/;

# Run unit tests
gci -r -dir ../TestResults | % { rm -r $_ }; dotnet test -c Release --coverlet --coverlet-output-format cobertura --coverlet-include "[LeanScreen]*"; dotnet reportgenerator -targetdir:coveragereport -reports:**/coverage.cobertura.*.xml -reporttypes:"html;jsonsummary"; start coveragereport/index.html;

# Run mutation tests for the full solution locally
gci -r -dir ../StrykerOutput | % { rm -r $_ }; dotnet stryker -o;
# CI discovers every **/*.Tests.csproj and runs Stryker from that test-project directory.
# It uses the shared source/stryker-config.json, except that FFmpeg disables
# coverage-based test selection because hosted per-test capture can miss rendering mutants.
# FFmpeg runs all tests against each mutant and fails if its initial test run fails.

# Pack and publish a pre-release to a local feed
$suffix="alpha001"; dotnet pack -c Release -o nu --version-suffix $suffix; dotnet nuget push "nu\*.*$suffix.nupkg" --source localdev; rd -r ../**/nu/;

# Publish examples
dotnet publish LeanScreen.CliTool -p:PublishSingleFile=true -p:DebugType=Embedded -r win-x64 -c Release --sc false
dotnet publish LeanScreen.CliTool -p:PublishSingleFile=true -p:DebugType=Embedded -r linux-x64 -c Release --self-contained

# Allow execute (Linux)
sudo chmod +x leanctl
```
