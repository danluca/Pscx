# PowerShell Community Extensions Light Changelog

## 4.0.2

* Added `Get-AppExecLinkTarget` to read the executable path stored in a
  Windows app execution alias.

* Added `Resolve-PhysicalPath` for canonical filesystem paths and
  `Get-FileType` for content-based file identification on Windows, Linux, and
  macOS.

* Updated the cryptography dependency override to 10.0.15, resolving the
  high-severity Xml and Pkcs audit failures. Builds now allow stable SDK 11
  through SDK roll-forward while retaining the .NET 10 target and PowerShell
  7.6 runtime baseline (#36).
* Updated YamlDotNet to 18.1.2 to address CVE-2026-142212.
* Updated the PowerShell SDK's WinHttpHandler dependency to 10.0.16 to
  address CVE-2026-133287.
* Fixed the guided updater masking GitHub HTTP 403/429 responses with an
  `HttpResponseHeaders` indexing error. Rate-limit failures now report the
  original status and the reset header when available.
* Fixed `Set-ReadOnly` failing to set the read-only attribute and mishandling
  filenames containing wildcard characters.

## 4.0.1 - October 5, 2026

* Reissued the PSCX 4.0 release as 4.0.1 because the existing `v4.0.0` tag
  cannot be recreated on GitHub. This release includes the fixes documented
  below for optional prerelease metadata in guided updates, local installation,
  and installation diagnostics.
* Release assets use `Pscx-4.0.1.zip` and matching checksum and SBOM names;
  modules install under their `4.0.1` version directories.

## 4.0.0 - October 4, 2026

PSCX 4.0 requires PowerShell 7.6 LTS (`7.6.x`) and .NET 10. This is a
breaking release; review the [migration guide](docs/MIGRATING_TO_4.0.md)
before upgrading from PSCX Light 3.x or older full/upstream PSCX versions.

The GitHub Release provides `Pscx-4.0.0.zip`, its SPDX SBOM, and SHA-256
checksums. Extract the ZIP directly onto `PSModulePath`; it contains versioned
`Pscx`, `Pscx.Archive`, `Pscx.Time`, and Windows-only `Pscx.WinAdmin` roots.
Optional sibling modules require explicit imports. CI-built PSCX DLLs are
Authenticode-unsigned; selected PowerShell files retain maintainer signatures.
Certificate trust remains an explicit, optional user action.

* Fixed guided updates, local installation and `Test-PscxInstallation` failing under strict mode when a stable module
  manifest omits optional prerelease metadata; version diagnostics now work
  for both stable and prerelease packages.
* Updated the bundled Windows pager to Less 710 and synchronized packaging,
  dependency-audit metadata, and documentation. The obsolete `lesskey.exe`
  compiler is no longer supplied upstream or included in the package.
* Fixed `Set-FileTime` (`touch`) rejecting existing files. It updates existing
  files without changing their contents and creates missing files. With no
  timestamp switches, it now updates only modified time; use `-Accessed
  -Modified` to retain the previous accessed-and-modified behavior. Omitted
  time continues to default to the current time.
* Started PSCX 4.0 development after publishing the stabilized PSCX 3.8.0
  release.
* Made module and child-module exports explicit, preventing accidental public
  API additions and removals.
* Made convenience aliases collision-aware: aliases are created normally when
  their names are available, existing commands are preserved unless
  `OverrideExistingAliases` is enabled, the CD submodule deliberately replaces
  `cd`, and PowerShell's built-in `help` command is never replaced.
* Added the previously internal `Remove-PathVariable` cmdlet to the supported
  public API with help, `ShouldProcess`, and packaged-module tests.
* Added explicit output metadata to retained core commands, structured
  `Test-Script -PassThru` parser results, and structured-by-default
  `Resolve-ErrorRecord` output with `-AsText` compatibility.
* Removed direct host output from Base64 conversion and documented
  `Set-PscxLocation -PassThru` as returning `PathInfo`.
* Completed the retained-command contract audit, added missing output metadata
  and common-parameter support, and added literal-path handling to
  `Get-ViewDefinition`.
* Moved `Read-PscxArchive`, `Write-PscxArchive`, and `Expand-PscxArchive` into
  an optional cross-platform `Pscx.Archive` module shipped beside `Pscx` in a
  unified release ZIP and backed by SharpCompress;
  removed SevenZipSharp and bundled 7-Zip binaries from the default package,
  and added safe-extraction and portable archive round-trip tests.
* Added the optional Windows-only `Pscx.WinAdmin` sibling module for nine
  lower-frequency ADO/OLE DB, batch-environment, short-path, and foreground
  window commands without loading them during the default import.
* Moved YAML conversion and its type accelerators into the cross-platform core,
  moved `Stop-RemoteProcess` into the Windows companion module with a modern
  CIM implementation, and made the .NET SDK policy accept stable 10.0.x
  feature bands.
* Removed PSCX's AD/DHCP, SQL Server-specific, and VHD commands in favor of the
  maintained Microsoft ActiveDirectory, DhcpServer, SqlServer, and Hyper-V
  modules, with replacement and installation guidance in the README.
* Removed low-value line-ending, sample-text, hex-formatting, string, uptime,
  garbage-collection, help, screen-capture, and WMI compatibility features;
  retained `Get-FileTail` and the link commands as thin wrappers over modern
  built-ins, and retained `Get-PscxHash` for its pipeline hashing behavior.
* Moved the NodaTime-backed PSCX types and the `isodate`, `zonedtime`,
  `offsettime`, `localtime`, `tz`, and `tzi` accelerators into the
  separately imported, cross-platform `Pscx.Time` sibling module; the default
  `Pscx` payload and import no longer include or load NodaTime.
* Modernized PATH-variable management with ordered duplicate removal,
  normalization and existence validation, platform-native case comparison
  with an explicit Unix `-CaseInsensitive` override, Windows persistent
  scopes, `ShouldProcess`, and structured `-PassThru` change results.
* Added task-oriented command discovery, a concise platform/support matrix,
  guidance on when PSCX adds value over nearby built-ins, and a PSCX Light
  3.x/legacy PSCX-to-4.0 migration guide.
* Added an explicitly invoked, cross-platform guided updater for GitHub Release
  discovery, stable/prerelease policy, checksum and package validation,
  confirmation and `-WhatIf`, and recoverable side-by-side versioned installs.
* Fixed installed-version discovery in the updater to ignore PSCX's nested
  binary module record, whose four-part assembly version is not Semantic
  Version 2.0 metadata; on Windows, successfully checksum-verified release ZIPs
  are now unblocked before extraction so installed files do not inherit Mark of
  the Web.
* Fixed GitHub release discovery to enumerate every release returned by the
  REST API before applying draft, prerelease, and version-selection policy.
* Added a portable, self-contained HTML dashboard over the authoritative test,
  coverage, and static-analysis results, generated consistently by local and CI
  test pipelines and uploaded with CI artifacts.
* Changed the unified release ZIP to the standard versioned PowerShell module
  layout so it can be extracted directly onto `PSModulePath` for discovery and
  side-by-side version-qualified imports.
* Included the maintainer's public code-signing root certificate with explicit
  Windows guidance for inspecting signatures and manually opting into trust;
  PSCX never installs the certificate or changes publisher trust automatically.
* Normalized generated MAML examples so terminal help no longer exposes
  Markdown code fences or invalid paragraph-separator characters.
* Strengthened static validation with time-bounded analyzer workers, canonical
  diagnostic deduplication, environment metadata, and a complete diagnostic
  report written before baseline enforcement.
* Prevented name-based imports from recursively auto-loading PSCX while its
  advertised compatibility aliases are being initialized.
* Prevented expected alias-discovery misses from polluting PowerShell's global
  error history during a successful PSCX import.
* Corrected updater discovery of installed prerelease metadata stored in
  module-manifest hashtables.
* Protected signed PowerShell files from Git line-ending conversion, made the
  signing tool remove stale signature blocks safely before re-signing, and
  added release-blocking validation for packaged Authenticode content hashes.
* Added a cross-platform local-build installer with platform-native user module
  paths, version-derived destinations, `-WhatIf`, and recoverable replacement
  of only the matching locally installed version.
* Classified tagged semantic prereleases as GitHub prereleases when creating
  draft releases, while retaining the maintainer's explicit publish step.

## 3.8.0 - August 2026

* Updated the runtime baseline to PowerShell 7.6 LTS and .NET 10.
* Corrected NodaTime date/time arithmetic forwarding defects.
* Enforced high/critical NuGet vulnerability policy and resolved the current
  vulnerable transitive dependency.
* Centralized version identity and replaced the legacy desktop workflow and
  post-build packaging scripts with one local/CI build entry point.
* Added Windows, Ubuntu, and macOS CI builds plus clean packaged-module import
  checks on the minimum and current PowerShell 7.6 versions.
* Established one release-blocking managed/Pester test pipeline with separate
  standard result files, managed and PowerShell coverage, and an aggregate
  status.
* Split pure logic tests into `Pscx.InternalTests`, classified the remaining
  legacy fixtures, and removed a non-reproducible external lab fixture.
* Expanded packaged-module Pester coverage for exports, help, aliases,
  providers, optional features, and representative public command behavior.
* Restored the declared `AddRegex` function, prevented a Windows helper from
  shadowing `AddAccelerator`, and included the optional VHD module in Windows
  packages.
* Corrected the public documentation for supported versions, platforms,
  command names, optional exports, and registered type accelerators.
* Replaced the manually maintained README command inventory with a generated,
  CI-validated catalog sourced from packaged manifests and command help.
* Replaced the snap-in-era help project and bespoke XML/XSLT generator with
  pinned Microsoft.PowerShell.PlatyPS, canonical Markdown command/about help,
  localized packaged MAML, and build/test validation.
* Standardized distribution on direct GitHub Release ZIPs with clean-install
  validation, SHA-256 checksums, and a pinned-tool SPDX SBOM; retained local,
  selective PowerShell signing while keeping CI-built PSCX binaries unsigned.
* Modernized optional-module manifests and made build, test, static-analysis,
  and local-signing tooling reliable with PowerShell 7.6 across Windows,
  Linux, and macOS.

## 3.7.0 - June 2025
* Upgraded to .NET 9.0, PowerShell Core 7.5
* Upgraded gsudo to 2.6
* Upgraded auxilary apps
  * less to 6.7.8
  * sevenzipsharp to 1.6
  * 7zip to 24.09
* Fixed Add-PathVariable to force prepend to bring the path location to the front of the variable when location already exists in the variable


## 3.6.5 - August 2024
* Upgraded to .NET 8.0, PowerShell Core 7.4
* Upgraded gsudo to 2.5.1
* Added YamlDotNet library to support marshalling to/from YAML format

## 3.6.4 - January 2023

* GitHub CI/CD build pipeline (aka Actions) and published artifacts
* Upgraded to .NET 6.0, PowerShell Core 7.2
* Enhanced CD module, jump to top/bottom of stack, ANSI colors, more shortcuts
* Minimum PowerShell version is 7.0
* Deprecated more of the limited use cmdlets or marked obsoleted (especialy as they utility has been superseeded by new PoSh releases, or obsoleted by new .Net releases)
  * e.g. *-MSMQueue
* Removed Prompt submodule - not working, of no real use due to plenty options for PoSh prompts much more refined.
  * [ompgit](https://gitlab.com/danluca/ompgit)
  * cross-platform [oh-my-posh](https://github.com/JanDeDobbeleer/oh-my-posh)
  * old PowerShell [oh-my-posh](https://github.com/JanDeDobbeleer/oh-my-posh2)
* Expand sort alias to Sort-Object in PS1 files - fixes Get-Parameter on Linux/macOS
* Updated Import-VisualStudioVars to support Visual Studio 2022. Thanks @weloytty (Bill Loytty)!
* Renamed less function to PscxLess.
* Renamed help function to PscxHelp.
* Renamed Get-ADObject to Get-PscxADObject.
* Removed Get-Help submodule - not really working, the Utility submodule PscxHelp is more effective
* Renamed Mount/Dismount-VHD to Mount/Dismount-PscxVHD.
* Changed Pscx to only override the built-in help function if PageHelpUsingLess Pscx.UserPreference is $true
* Renamed Expand-Archive to Expand-PscxArchive and Read-Archive to Read-PscxArchive.
* Renamed Set-LocationEx to Set-PscxLocation.
* Removed all *-Clipboard commands - superseeded by built-in PowerShell utilities
* Renamed Get-Uptime to Get-PscxUptime.
* Renamed Join-String to Join-PscxString.
* Removed the gcb alias that now conflicts with the built-in gcb alias
* Fixed Expand-PscxArchive help topic to remove references to the Format parameter - this parameter does not exist.
* Changed help function to default to displaying Full help details.

## 3.5.0 - September 20, 2021

* Upgraded to .NET 5.0, PowerShell Core 7.1
* Extracted out Windows specific cmdlets & supporting code into dedicated assembly
- Fix New-*Link cmdlets due to path parameter constraints errors
* Removed more of the obscure cmdlets that are unlikely to be used

## 3.4.0 - March 12, 2020

* Converted to PowerShell Core 7 compliance, MacOS friendly
* Trimmed down the number of cmdlets and features to most useful ones


## Older changes

* See the Release notes for version 3.3.2 and older at https://github.com/Pscx/Pscx/blob/master/ReleaseNotes.txt
