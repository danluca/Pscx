---
document type: cmdlet
external help file: Pscx.dll-Help.xml
HelpUri: ''
Locale: en-US
Module Name: Pscx
ms.date: 12/27/2026
PlatyPS schema version: 2024-05-01
title: Get-FileType
---

# Get-FileType

## SYNOPSIS

Identifies filesystem entries and common file formats from their contents.

## SYNTAX

### Path (Default)

```
Get-FileType [-Path] <String[]> [<CommonParameters>]
```

### LiteralPath

```
Get-FileType -LiteralPath <String[]> [<CommonParameters>]
```

## ALIASES

None

## DESCRIPTION

Returns a structured result for each filesystem entry. It uses filesystem
metadata and samples up to 8 KiB of regular file contents without using the
filename extension. It recognizes common image, audio, video, document,
archive, executable, and database signatures. For text, it recognizes ASCII,
UTF-8, and BOM-marked UTF-16 and UTF-32.

Directories, symbolic links, Windows junctions, and Unix special files such as
FIFOs are reported from metadata. A link in the last path component is
reported as a link, including its target as stored in the link. To classify its
target, pass the output of `Resolve-PhysicalPath` as a literal path.

## EXAMPLES

### Example 1 - Identify files in a directory

```powershell
Get-FileType -Path ./downloads/* | Select-Object Path, Type, MimeType
```

Returns the detected type and media type for each matching entry.

### Example 2 - Inspect a link's target

```powershell
$target = Resolve-PhysicalPath -LiteralPath ./current-report
Get-FileType -LiteralPath $target
```

Resolves the link and classifies the file at its target.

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

### Pscx.Commands.IO.FileTypeInfo

Returns an object with `Path`, `Type`, `MimeType`, `Encoding`, and
`LinkTarget`. Encoding and link target are populated when applicable.

## NOTES

The signature set is smaller than the database used by Unix `file`. Unknown
binary formats are reported as `Binary data`. Container formats such as ZIP
are identified at the container level. Sample-based detection is advisory.

## RELATED LINKS

- [Get-TextFileInfo]()
- [Resolve-PhysicalPath]()
