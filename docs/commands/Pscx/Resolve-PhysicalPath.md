---
document type: cmdlet
external help file: Pscx.dll-Help.xml
HelpUri: ''
Locale: en-US
Module Name: Pscx
ms.date: 12/27/2026
PlatyPS schema version: 2024-05-01
title: Resolve-PhysicalPath
---

# Resolve-PhysicalPath

## SYNOPSIS

Resolves existing filesystem paths to their absolute physical locations.

## SYNTAX

### Path (Default)

```
Resolve-PhysicalPath [-Path] <String[]> [<CommonParameters>]
```

### LiteralPath

```
Resolve-PhysicalPath -LiteralPath <String[]> [<CommonParameters>]
```

## ALIASES

None

## DESCRIPTION

Returns an absolute path for each existing file or directory. It uses the
current PowerShell filesystem location and supports filesystem PSDrives.
Symbolic links, Windows junctions, and other filesystem redirects are resolved
in both parent directories and the final component. Parent navigation (`..`)
uses the resolved target directory. Missing paths, dangling links, and link
loops produce errors.

## EXAMPLES

### Example 1 - Find where a linked directory stores a file

```powershell
Resolve-PhysicalPath -LiteralPath ./current/config.json
```

Returns the physical path to the file through the `current` directory.

### Example 2 - Resolve multiple paths from the pipeline

```powershell
Get-ChildItem -Path ./downloads/*.zip | Resolve-PhysicalPath
```

Returns one absolute path string per input item.

## PARAMETERS

### -LiteralPath

Specifies filesystem paths exactly as written, including any wildcard characters
in the names.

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

Accepts path strings and objects with a `Path` or `PSPath` property.

## OUTPUTS

### System.String

Returns an absolute physical path for each resolved item.

## NOTES

This command requires the whole path to exist, like GNU `realpath -e`.
A hard link is already a physical name for a file and retains its name.
Unix mount points retain their names in the filesystem namespace.

## RELATED LINKS

- [Resolve-Path]()
