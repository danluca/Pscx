---
document type: cmdlet
external help file: Pscx.Win.dll-Help.xml
HelpUri: ''
Locale: en-US
Module Name: Pscx.Win
ms.date: 12/27/2026
PlatyPS schema version: 2024-05-01
title: Get-AppExecLinkTarget
---

# Get-AppExecLinkTarget

## SYNOPSIS

Gets the executable path stored in a Windows app execution alias.

## SYNTAX

### Path (Default)

```
Get-AppExecLinkTarget [-Path] <String[]> [<CommonParameters>]
```

### LiteralPath

```
Get-AppExecLinkTarget -LiteralPath <String[]> [<CommonParameters>]
```

## ALIASES

None

## DESCRIPTION

`Get-AppExecLinkTarget` reads the executable path from the reparse data of
an app execution alias. Windows commonly exposes these aliases in
`$env:LOCALAPPDATA/Microsoft/WindowsApps`.

The command returns one string for each alias and skips other filesystem
entries. It reports errors for missing paths or unreadable alias data.
It reads metadata without launching the alias or its target.

## EXAMPLES

### Example 1 - Inspect the Windows Terminal alias

```powershell
$aliasPath = Join-Path $env:LOCALAPPDATA 'Microsoft/WindowsApps/wt.exe'
Get-AppExecLinkTarget -LiteralPath $aliasPath
```

Returns the executable path recorded in the Windows Terminal alias when the
alias is installed.

### Example 2 - Inspect installed executable aliases

```powershell
$aliasDirectory = Join-Path $env:LOCALAPPDATA 'Microsoft/WindowsApps'
Get-ChildItem -LiteralPath $aliasDirectory -Filter '*.exe' -File |
    Get-AppExecLinkTarget
```

Returns the stored executable paths for matching app execution aliases.

## PARAMETERS

### -LiteralPath

Specifies filesystem paths exactly as written. Wildcards are treated literally.

```yaml
Type: System.String[]
DefaultValue: ''
SupportsWildcards: false
Aliases:
- PSPath
ParameterSets:
- Name: LiteralPath
  Position: Named
  IsRequired: true
  ValueFromPipeline: false
  ValueFromPipelineByPropertyName: true
  ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ''
```

### -Path

Specifies one or more filesystem paths. Wildcards are supported.

```yaml
Type: System.String[]
DefaultValue: ''
SupportsWildcards: true
Aliases: []
ParameterSets:
- Name: Path
  Position: 0
  IsRequired: true
  ValueFromPipeline: true
  ValueFromPipelineByPropertyName: true
  ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ''
```

### CommonParameters

This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable,
-InformationAction, -InformationVariable, -OutBuffer, -OutVariable, -PipelineVariable,
-ProgressAction, -Verbose, -WarningAction, and -WarningVariable. For more information, see
[about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### System.String

Accepts path strings and filesystem items from the pipeline.

## OUTPUTS

### System.String

Returns the executable path recorded in each app execution alias.

## NOTES

This command is available in the default import of the Full Windows package.
The stored path can point to a launcher or stub in a protected directory.

## RELATED LINKS

- [Get-ReparsePoint]()
