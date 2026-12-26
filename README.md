# UnityDoctor

[![CI](https://github.com/srktnc/unitydoctor/actions/workflows/ci.yml/badge.svg)](https://github.com/srktnc/unitydoctor/actions/workflows/ci.yml) · **[Interactive demo](https://srktnc.github.io/unitydoctor/)** · [Download](https://github.com/srktnc/unitydoctor/releases/latest) · [MIT](LICENSE)

Scan Unity projects for missing scripts, duplicate GUIDs, import settings and assembly cycles.

## Package installation

Install the .NET 10 tool from [NuGet.org](https://www.nuget.org/packages/Srktnc.UnityDoctor/0.1.0).

```sh
dotnet tool install --global Srktnc.UnityDoctor --version 0.1.0
```

With [Homebrew](https://github.com/srktnc/homebrew-packages#homebrew), review the [formula](https://github.com/srktnc/homebrew-packages/blob/main/Formula/unitydoctor.rb) before trusting it.

```sh
brew tap srktnc/packages
brew trust --formula srktnc/packages/unitydoctor
brew install srktnc/packages/unitydoctor
```

## Scan a Unity project

Install the .NET 10 SDK. Download the release .nupkg into a directory named packages.

```sh
dotnet tool install --tool-path ./tools --add-source ./packages Srktnc.UnityDoctor --version 0.1.0
./tools/unitydoctor scan ./MyGame review.html
./tools/unitydoctor scan ./MyGame review.json
```

Open the HTML locally or load the JSON in the demo. Omit the output path for JSON on stdout. The tool requires a new output file. Run `dotnet run --project src -- scan examples/Project` to see intentionally broken fixtures.

| Status | Interpretation |
| --- | --- |
| 0 | No blocking findings, review hints may remain |
| 1 | Empty script slots, GUID problems or assembly errors |
| 2 | Input, usage or output error |

## How it works

The scanner reads Assets without launching Unity. It checks top-level metadata GUIDs, adjacent files, script slots in text-serialized scenes, assets and prefabs, and assembly dependencies. It flags texture import limits over 4096, readable models and PCM import settings for review. Import limits are configuration values. They do not reveal actual resident memory.

Unknown script GUIDs may belong to packages. A project can require Read/Write access for runtime mesh edits. Review these findings before changing settings. Binary Unity assets and conditional compilation are outside the scan. No assets are modified.

The graph analyzer is vendored from [AssemblyLens 0.1.0](https://github.com/srktnc/assemblylens/tree/v0.1.0) under the MIT license.


## Verification

```sh
dotnet run --project tests -c Release
dotnet pack src -c Release -o build
```

[Examples](examples/) · [Contributing](CONTRIBUTING.md) · [Changes](CHANGELOG.md)
