<p align="center">
  <img width="128" align="center" src="./Assets/IfcToolbox_Applogo.png">
</p>
<h1 align="center">
  IFC Toolbox
</h1>
<p align="center">
  Simple tools for processing IFC files: optimize, relocate, split, combine, convert, anonymize and validate.
</p>
<p align="center">
  <a style="text-decoration:none" href="https://github.com/TrungVuDuy/tvd-ifcToolBox/releases">
    <img src="https://img.shields.io/github/v/release/TrungVuDuy/tvd-ifcToolBox?include_prereleases&label=download" alt="Latest release" />
  </a>
  <a style="text-decoration:none" href="https://github.com/TrungVuDuy/tvd-ifcToolBox/actions/workflows/build.yml">
    <img src="https://github.com/TrungVuDuy/tvd-ifcToolBox/actions/workflows/build.yml/badge.svg" alt="Build" />
  </a>
  <a style="text-decoration:none" href="LICENSE">
    <img src="https://img.shields.io/badge/licence-GPL--3.0-blue" alt="GPL-3.0" />
  </a>
</p>

> **About this repository.** This is a modified continuation of [IfcToolbox](https://github.com/youshengCode/IfcToolbox) by Yousheng Wang, which is no longer maintained upstream. It was imported from upstream version 1.2.1 and modified from September 2026 onwards: moved to .NET 8 and xbim 6, a desktop app rebuilt in WinUI 3 (the original app's source was never published), IDS 1.0 validation, IFC 4.3 support, the IFC Combiner, glTF output, a rewritten bSDD client and the `ifctoolbox` command line tool. The git history records every change. Credit for the original app, its design and its tools goes to its author; see [The original IFC Toolbox](#the-original-ifc-toolbox).

<p align="center">
  <img src="./docs/images/tools.png" width="800" alt="The IFC Toolbox desktop app">
</p>

## Download

From [Releases](https://github.com/TrungVuDuy/tvd-ifcToolBox/releases), for Windows 10 1809 or later, 64-bit:

| File | What it is |
|---|---|
| `IfcToolbox-setup-win-x64.exe` | The desktop app with a setup program. Installs for your user without administrator rights, adds a Start menu entry and an uninstaller, and can add IFC Toolbox to "Open with" for `.ifc` and `.ids` files. |
| `IfcToolbox-app-win-x64.zip` | The same app without installing: unzip it anywhere and run `IfcToolbox.exe`. |
| `ifctoolbox-cli-win-x64.zip` | The [command line tool](#command-line), a single `ifctoolbox.exe`. |

Nothing else needs installing: .NET, the Windows App SDK and IfcConvert come with them. The releases are not code signed yet ([code signing policy](CODE_SIGNING.md)), so Windows may say it protected your PC: choose **More info**, then **Run anyway**.

How to use each tool: [user guide](docs/user-guide.md) · [hướng dẫn sử dụng](docs/huong-dan.md).

## Tools in the box

- **IFC Optimizer** – Reduce the size of large IFC files by merging duplicate resource instances, and remove floating point noise by rounding coordinates.
- **IFC Relocator** – Move the world and the project coordinate system, or align them to another model. Change a model's length unit (millimetres, centimetres, metres), rescaling every length. Georeference IFC4 and IFC 4.3 models with a projected CRS and a map conversion (IfcMapConversion, and IfcMapConversionScaled on IFC 4.3).
- **IFC Splitter** – Split by object type, site, building or level, or by objects picked in the hierarchy. IFC 4.3 infrastructure models also split by facility (road, railway, bridge, marine facility) and facility part (carriageway, track, deck…).
- **IFC Combiner** – Combine models of the same schema into one file with a single project, for example architecture, structure and MEP. Sites, buildings and storeys that are the same (same GlobalId, or same name) and placed alike are merged; an element found in several files is copied once; duplicate GlobalIds are renewed; a model in another length unit is converted. Not in the original app.
- **IFC Converter** – Convert to glTF (.glb), OBJ, Collada (.dae), STEP, IGES, XML, SVG floor plans, IFC, xeokit JSON, RDF Turtle and HDF5 with IfcOpenShell's IfcConvert 0.8.5, IFC 4.3 included.
- **IFC Anonymizer** – Remove people, organisations, addresses and the authoring application, and replace product names and brands by rule, before sharing a model for a tender or a competition.
- **IFC Validator** – Check a model against an [Information Delivery Specification](https://www.buildingsmart.org/standards/bsi-standards/information-delivery-specification-ids/) (IDS 1.0): entity, attribute, property, classification, material and partOf facets, with restrictions, cardinality and unit conversion, verified against all 307 runnable cases of the official buildingSMART test suite. Requirements can also be picked from the buildingSMART Data Dictionary (bSDD) and saved as an `.ids` file to share.

Every tool reads IFC2X3, IFC4 and IFC 4.3 (IFC4X3_ADD2, ISO 16739-1:2024), and writes a new file next to the one it read.

## Desktop app

<p align="center">
  <img src="./docs/images/splitter.png" width="420" alt="Splitting an IFC 4.3 road by facility part">
  <img src="./docs/images/validator.png" width="420" alt="Validating a model against an IDS file">
</p>

The interface is in English and Vietnamese (Tiếng Việt). It follows the Windows display language, or the one chosen under Settings > Languages. Messages from the IFC engine itself, such as IDS failure details, stay in English.

<p align="center">
  <img src="./docs/images/relocator-vi.png" width="640" alt="The IFC Relocator in Vietnamese, showing a georeferenced model">
</p>

Settings are kept in `%LOCALAPPDATA%\IfcToolbox\settings.json`; if the app crashes it describes why in `crash.log` beside them. Under Settings > IfcConvert another IfcConvert build can be used instead of the bundled 0.8.5.

## Command line

```
ifctoolbox info model.ifc
ifctoolbox validate model.ifc --ids requirements.ids --report findings.csv
ifctoolbox convert model.ifc --format glb
ifctoolbox split road.ifc --by facility --list
ifctoolbox split road.ifc --by part --item "#146"
ifctoolbox combine architecture.ifc structure.ifc mep.ifc -o building.ifc
ifctoolbox units model.ifc --to m
ifctoolbox optimize model.ifc --precision 4 --output small.ifc
ifctoolbox anonymize model.ifc
ifctoolbox georef model.ifc --crs EPSG:25832 --eastings 333000 --northings 5800000
```

Exit codes: `0` success, `1` the model failed validation, `2` usage error, `3` error. `validate` exiting with `1` lets it gate a CI pipeline; add `--json` to `info`, `validate` or `georef` for machine readable output. `ifctoolbox <command> --help` lists every option.

Download `ifctoolbox-cli-win-x64.zip` from Releases, or build it as below. IfcConvert is used from beside `ifctoolbox.exe`; set the `IFCTOOLBOX_IFCCONVERT` environment variable to use another build.

## Building from source

Needs the .NET 8 SDK on Windows. The first build downloads IfcConvert 0.8.5 from IfcOpenShell's release and checks its SHA-256 (see `IfcToolbox.IfcConvert`).

```
dotnet build IfcToolbox.sln -c Release
dotnet test IfcToolbox.sln -c Release
```

The desktop app, self-contained, and its setup program (`build-installer.ps1` installs [Inno Setup](https://jrsoftware.org/isinfo.php) when it is missing):

```
dotnet publish IfcToolbox.App -c Release -p:DebugType=none -o publish/IfcToolbox-app-win-x64
./installer/build-installer.ps1 -Version 2.0.0-dev
```

The standalone command line tool:

```
dotnet publish IfcToolbox.Cli -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o publish/ifctoolbox-win-x64
```

Every CI run uploads the app, its setup program and the command line tool as artifacts. Pushing a `v*` tag makes a GitHub release with all three; [release-notes](release-notes) holds the notes for each.

Projects:

- `IfcToolbox.Core` – IFC building blocks: IDS, bSDD, editors, hierarchy, georeferencing, IfcConvert integration.
- `IfcToolbox.Tools` – One processor per tool, used by the app and the command line.
- `IfcToolbox.App` – The WinUI 3 desktop app. Its text is in `Strings/<language>/Resources.resw`.
- `IfcToolbox.Cli` – The `ifctoolbox` command line tool.
- `IfcToolbox.IfcConvert` – Packaging only: brings IfcConvert next to whoever references it.
- `IfcToolbox.Tests` – xUnit tests for Core, Tools, the command line and the app's strings.
- `IfcToolbox.Examples` – A console example of calling the tools from code.

To add a language to the app, copy `IfcToolbox.App/Strings/en-US/Resources.resw` to a folder named after the language (for example `de-DE`), translate the values, and add the language to `Loc.Languages` in `IfcToolbox.App/Services/Loc.cs`; the tests check that every key is there and every `{0}` is kept.

## Licence

[GPL-3.0](LICENSE) © 2021 [Yousheng Wang](https://github.com/youshengCode). Modifications from 2026 by their respective contributors, under the same licence.

IFC Toolbox builds on [xbim Essentials](https://docs.xbim.net/) (CDDL-1.0), [IfcOpenShell](https://ifcopenshell.org/) IfcConvert (LGPL-3.0), the [buildingSMART Data Dictionary](https://www.buildingsmart.org/users/services/buildingsmart-data-dictionary/), the Windows App SDK, Serilog and CsvHelper. The complete list, with copyright notices and where the source code is, is in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md); the licence texts are in [licenses](licenses). Both are shipped with the app and the command line tool.

## The original IFC Toolbox

IFC Toolbox was created by [Yousheng Wang](https://github.com/youshengCode) and published in the Microsoft Store (version 1.2.1), designed for no-code users. That app, its releases, its documentation and its community translations belong to the original project, which this repository does not maintain.

- [The original repository](https://github.com/youshengCode/IfcToolbox) and its [documentation](https://youshengcode.github.io/IfcToolbox.Doc/#/)
- [IFC Toolbox in the Microsoft Store](https://www.microsoft.com/en-us/p/ifc-toolbox/9n77phd2h471)
- One of the proposals in the [openBIM Marketplace](https://technical.buildingsmart.org/misc/openbim-marketplace/) at the buildingSMART International Summit 2021, and part of the [OSArch](https://osarch.org/) community

Videos about the original app:

- [IfcToolbox: Simple tools for processing IFC files](https://vimeo.com/642715854) – Yousheng Wang, buildingSMART International Summit 2021
- [IFC Toolbox – OSArch Monthly Meetup #18](https://www.youtube.com/watch?v=UIzos3MJF3c)
- [IFC Toolbox in 5 minutes – Speckle Connect! 2021](https://www.youtube.com/watch?v=ctOM7cfJDO0)
- [How to Edit IFC Files – IFCToolbox](https://www.youtube.com/watch?v=iwL_e6LAOQk) – Javad Hamidi

If you like the original app, you can [sponsor its author on GitHub](https://github.com/sponsors/youshengCode).
