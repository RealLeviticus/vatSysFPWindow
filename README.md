<h1 align="center">
  Eurocat Flight Plan Window
</h1>

<h3 align="center">
  A vatSys extension that shows a Flight Plan Window with the layout of the Eurocat (TAAATS) window.

  [![GitHub Workflow Status](https://img.shields.io/github/actions/workflow/status/YuKitsune/vatSysFPWindow/build.yml?branch=main)](https://github.com/YuKitsune/vatSysFPWindow/actions/workflows/build.yml)
  [![License](https://img.shields.io/github/license/YuKitsune/vatSysFPWindow)](https://github.com/YuKitsune/vatSysFPWindow/blob/main/LICENSE)
  [![Latest Release](https://img.shields.io/github/v/release/YuKitsune/vatSysFPWindow?include_prereleases)](https://github.com/YuKitsune/vatSysFPWindow/releases)
</h3>

## Features

- Opens in place of the vatSys Flight Plan Window.
- Eurocat-style layout.
- Integration with various third-party plugins.

## Installation

Download one of these files from the [latest release](https://github.com/YuKitsune/vatSysFPWindow/releases):

- `EurocatFlightPlanWindowExtension.<version>.vsext`: The extension. The [vatSys Extension Host](https://github.com/YuKitsune/vatSysToolbox/tree/main/source/VatSysExtensionHost) must be installed. Put the file in `<profile>\Plugins` or `<vatSys directory>\bin\Plugins`.
- `EurocatFlightPlanWindowPlugin.<version>.zip`: The plugin, for vatSys without the extension host. Extract it to a directory in `<profile>\Plugins` or `<vatSys directory>\bin\Plugins`, then run `unblock-dlls.bat`.

**Do not install both.**

## Functions

| Button | Function |
|---|---|
| NEXT, PREV | Not supported.|
| CRE | Creates a flight plan, from an empty window or with the displayed flight plan as a template. |
| CRTE | Creates a flight plan with graphical route creation on the ASD |
| RPL, STE | Not supported.|
| PRL | Changes the Pilot Reported Level.|
| EST | Not supported.|
| MOD | Modifies the flight plan.|
| TMA | Changes the departure and arrival data. |
| HOLD | Initiates a hold with the [Hold plugin](https://github.com/YuKitsune/HoldPlugin), or terminates it if HOLD POINT is empty. |
| BACK | Not supported.|
| CFL | Changes the Cleared Flight Level.|
| DEP | Activates the flight plan manually. An empty ATD departs the flight now. |
| CDEP | Cancels the departure. |
| EXIT | Not supported.|
| ACC | Accepts the handoff. |
| HND | Opens the vatSys handoff menu. |
| HND/I | Changes the automatic handoff status with the [Auto Handoff Extension](https://github.com/YuKitsune/AutoHandoffExtension). `A` enables automatic handoff, `M` disables it. |
| CNL | Cancels the flight plan. |
| INHI | Inhibits the flight plan, or stops inhibiting it. |
| SUP | Not supported.|
| MCOU | Couples the flight plan to the selected track. |
| DCOU | Decouples the flight plan from its track. |
| TRS, FMF | Not supported.|
| AUR | Not supported.|
| JTRF | Not supported.|
| CMC | With the [CPDLC plugin](https://github.com/YuKitsune/CPDLCPlugin): instructs the aircraft to log on (CM logon) to the centre in CM CONT, and (for simulation) changes the next data authority if you change NDA. An empty NDA returns it to the calculated value. |
| PRINT STRIP, PRINT FDR | Not supported.|
| RTE | Shows or hides the graphic route. |
| Clear | Clears all the fields except ACID, and sets the default values of a new flight plan.|
| FPCF | Not supported.|
| Enter | Commits the changes.|
| Escape | Discards the changes |

### Messages to other plugins

HOLD, CMC, and HND/I use the plugin messages of the Hold and CPDLC plugins, and of the Auto Handoff extension (see `Integrations`). Some of these messages are new in the plugins, on a branch that is not released yet:

| Message type | Plugin | Description |
|---|---|---|
| `dev.eoinmotherway.hold.initiate-hold` | Hold | Initiates the hold. Payload: `{ Callsign, WaypointName, ExitTime }`. |
| `dev.eoinmotherway.hold.terminate-hold` | Hold | Terminates the hold. Payload: `{ Callsign }`. |
| `dev.eoinmotherway.hold.get-hold` | Hold | Request. Payload: `{ Callsign }`. Reply: `{ WaypointName, ExitTime }`, or nulls if the aircraft does not hold. |
| `dev.eoinmotherway.cpdlc.get-next-data-authority` | CPDLC | Request. Payload: `{ Callsign }`. Reply: `{ NextDataAuthority }`. |
| `dev.eoinmotherway.cpdlc.change-next-data-authority` | CPDLC | Request. Payload: `{ Callsign, NextDataAuthority }` (empty clears the change). Reply: `{ NextDataAuthority, Error }`. |
| `dev.eoinmotherway.cpdlc.instruct-logon` | CPDLC | Request. Payload: `{ Callsign, StationId }`. Reply: `{ Error }`. |
| `dev.eoinmotherway.autohandoff.get-auto-handoff-state` | Auto Handoff | Request. Payload: `{ Callsign }`. Reply: `{ Callsign, IsEnabled }`. |
| `dev.eoinmotherway.autohandoff.set-auto-handoff-state` | Auto Handoff | Request. Payload: `{ Callsign, IsEnabled }`. Reply: the new state. |

Until a plugin handles a request, the function shows the error in the message area after the request times out (3 seconds). HOLD still initiates and terminates holds.

## Plugin messages

The mailbox name of the extension is `xyz.actuallyleviticus.flight-plan-window`.

| Message type | Direction | Description |
|---|---|---|
| `xyz.actuallyleviticus.flight-plan-window.toggle` | To the extension | Selects the other Flight Plan Window. The message has no content. |
| `xyz.actuallyleviticus.flight-plan-window.enabled` | Broadcast | The window of this extension is selected. Sent when the extension starts, and when the selection changes. |
| `xyz.actuallyleviticus.flight-plan-window.disabled` | Broadcast | The vatSys window is selected. Sent when the extension starts, and when the selection changes. |

## Project structure

`source/EurocatFlightPlanWindow` is the only project. It builds as the extension, and with `-p:BuildAsPlugin=true` as the plugin.

| Directory | Contents |
|---|---|
| `Contracts` | The MediatR requests. Each flight plan function has its own request. |
| `Handlers` | One MediatR handler for each request. The handlers do the flight plan functions with vatSys. |
| `Behaviours` | `FlightPlanWindowErrorBehaviour` shows the errors of the handlers in the message area of the window. |
| `Messages` | The CommunityToolkit messages that the handlers and vatSys send to the view models. |
| `FlightPlans` | The flight plan logic that the handlers and the view model share: the field values, the function availability, the flight category, the levels, the runways and procedures, and the text conversions. |
| `Integrations` | The messages to the Hold and CPDLC plugins, and the code that sends them. |
| `ViewModels` | The CommunityToolkit view models. They keep the state of the window, and send the requests. |
| `Views` | The WPF view. It uses the styles and the controls of `VatSysExtensions.Wpf`. |
| `VatSys` | The vatSys integration: the Harmony patches that replace the vatSys window, the vatSys events, and the internal vatSys members. |
| `Settings` | The selection of the Flight Plan Window, and the file that keeps it. |

### How a function button works

```mermaid
flowchart LR
    View["FlightPlanView"]
    ViewModel["FlightPlanViewModel"]
    Behaviour["FlightPlanWindowErrorBehaviour"]
    Handler["Handler (e.g. SetClearedLevelHandler)"]
    vatSys["vatSys"]

    View -- command --> ViewModel
    ViewModel -- "MediatR request (e.g. SetClearedLevelRequest)" --> Behaviour
    Behaviour --> Handler
    Handler --> vatSys
    Handler -- "ShowFlightPlanMessage / FlightPlanUpdatedMessage" --> ViewModel
    Behaviour -- "FlightPlanWindowErrorMessage" --> ViewModel
```

1. The button runs a command of the view model. The view model sends the request of the function with MediatR. The request has the ID of the window, and the callsign of the flight plan.
2. The handler does the function. If the function cannot be done, the handler throws a `FlightPlanFunctionException` or an `FDRParseException`.
3. `FlightPlanWindowErrorBehaviour` catches the exception, and sends a `FlightPlanWindowErrorMessage` to the window. The window shows the error in its message area.
4. The handler sends a `ShowFlightPlanMessage` to show a flight plan in the window, or a `FlightPlanUpdatedMessage` when it changes a flight plan.

To add a function button:

1. Add a request to `Contracts`. A function for the flight plan of the window inherits from `FlightPlanFunctionRequest`.
2. Add a handler for the request to `Handlers`.
3. Add a `[RelayCommand]` to `FlightPlanViewModel` that sends the request, and a `Can...` property for its availability.
4. Bind the button in `FlightPlanView.xaml` to the command.

A function with fields is a mode: add a value to `FlightPlanWindowMode`, the fields to `FlightPlanViewModel`, a `Begin...` method that shows them with `BeginFunction`, and a case in `EnterPressed` that sends the request. Use a `ToggleButton` with `IsChecked` bound to `ActiveMode`.

## Building

You need a Windows computer with the [.NET SDK](https://dotnet.microsoft.com/download) in `global.json` and [.NET Framework 4.7.2](https://dotnet.microsoft.com/download/dotnet-framework) or later.
If vatSys is not installed, the build downloads it.

```shell
dotnet tool restore
dotnet fallout Compile
```

If you do not want to install the tool, use the build scripts in place of `dotnet fallout`: `./build.sh` on macOS and Linux, or `.\build.cmd` on Windows.

To compile the extension and install it into vatSys for testing:

```shell
dotnet fallout install-extension --profile-name "<profile name>"
```

The `Debug` configuration installs the extension package to `Documents\vatSys Files\Profiles\<profile name>\Plugins\EurocatFlightPlanWindow - Debug.vsext`.
Without `--profile-name`, the build installs the extension globally, to `<vatSys directory>\bin\Plugins`, which may require administrator privileges.
While vatSys runs, you can run `install-extension` again, and then select **Reload** in the Extension Manager to load the new build.

To install the plugin instead, use `install-plugin`. To remove both, use `Uninstall`.

## Distribution

The repository uses [release-please](https://github.com/googleapis/release-please) and [Conventional Commits](https://www.conventionalcommits.org/):

1. When you push commits to `main`, the `build` workflow compiles the extension.
2. The `release-please` workflow opens or updates the release pull request, which updates `CHANGELOG.md`, `version.txt`, and `extension.json`.
3. When you merge the release pull request, release-please creates the `v<version>` tag and the GitHub release.
4. The `release` workflow builds the extension and the plugin, and uploads both to the release.

The build merges the dependencies into the assembly of each build with [ILRepack](https://github.com/gluck/il-repack), so that other plugins cannot load different versions of them.
Harmony stays a separate assembly (`0Harmony.dll`), because the plugins that use Harmony share it.

## Resources

- [vatSys Extensions](https://github.com/YuKitsune/vatSysToolbox)
- [Fallout](https://github.com/Fallout-build/Fallout)
