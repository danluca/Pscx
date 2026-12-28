using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Management.Automation;

namespace Pscx.Commands.IO
{
    [Cmdlet(VerbsCommon.Get, PscxNouns.FileType, DefaultParameterSetName = "Path")]
    [OutputType(typeof(FileTypeInfo))]
    [Description("Identifies filesystem entries and common file formats from their contents.")]
    public sealed class GetFileTypeCommand : FileSystemInspectionCommand
    {
        protected override void ProcessInputPath(string path)
        {
            IReadOnlyList<string> candidates;
            try
            {
                candidates = GetFileSystemPaths(path);
            }
            catch (Exception exception) when (IsPathError(exception))
            {
                WritePathError(exception, "FileTypeDetectionFailed", path);
                return;
            }

            foreach (string candidate in candidates)
            {
                if (Stopping)
                    return;

                try
                {
                    WriteObject(FileTypeDetector.Detect(candidate));
                }
                catch (Exception exception) when (IsPathError(exception))
                {
                    WritePathError(exception, "FileTypeDetectionFailed", candidate);
                }
            }
        }
    }
}
