using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Management.Automation;
using System.Runtime.InteropServices;
using System.Text;
using Pscx.Win.Fwk.IO.Ntfs;
using IOPath = System.IO.Path;

namespace Pscx.Win.Commands.IO.Ntfs
{
    [Cmdlet(VerbsCommon.Get, PscxWinNouns.AppExecLinkTarget, DefaultParameterSetName = "Path")]
    [Description("Gets the executable path stored in a Windows app execution alias.")]
    [OutputType(typeof(string))]
    [RelatedLink(typeof(GetReparsePointCommand))]
    public sealed class GetAppExecLinkTargetCommand : PSCmdlet
    {
        [Parameter(Mandatory = true, Position = 0, ParameterSetName = "Path",
            ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
        [ValidateNotNullOrEmpty]
        [SupportsWildcards]
        public string[] Path { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "LiteralPath", ValueFromPipelineByPropertyName = true)]
        [ValidateNotNullOrEmpty]
        [Alias("PSPath")]
        public string[] LiteralPath { get; set; }

        protected override void ProcessRecord()
        {
            bool literal = ParameterSetName == "LiteralPath";
            foreach (string path in literal ? LiteralPath : Path)
            {
                if (Stopping)
                    return;

                IReadOnlyList<string> candidates;
                try
                {
                    candidates = GetCandidates(path, literal);
                }
                catch (Exception exception) when (exception is SessionStateException or ProviderInvocationException
                    or ArgumentException or NotSupportedException)
                {
                    ReportError(exception, path);
                    continue;
                }

                foreach (string candidate in candidates)
                {
                    if (Stopping)
                        return;

                    try
                    {
                        string filePath = IOPath.IsPathFullyQualified(candidate) ? candidate
                            : IOPath.GetFullPath(candidate, SessionState.Path.CurrentFileSystemLocation.ProviderPath);
                        string target = ReparsePointHelper.GetAppExecLinkTarget(filePath);
                        if (target != null)
                            WriteObject(target);
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                        or InvalidDataException or COMException or ArgumentException)
                    {
                        ReportError(exception, candidate);
                    }
                }
            }
        }

        private IReadOnlyList<string> GetCandidates(string path, bool literal)
        {
            ProviderInfo provider;
            IReadOnlyList<string> candidates = literal
                ? new[] { SessionState.Path.GetUnresolvedProviderPathFromPSPath(path, out provider, out _) }
                : SessionState.Path.GetResolvedProviderPathFromPSPath(path, out provider);

            if (provider.Name != "FileSystem")
                throw new NotSupportedException("The path must use the FileSystem provider.");
            if (candidates.Count == 0)
                throw new ItemNotFoundException($"No items match '{path}'.");
            return candidates;
        }

        private void ReportError(Exception exception, string path)
        {
            var category = exception switch
            {
                UnauthorizedAccessException => ErrorCategory.PermissionDenied,
                ItemNotFoundException or FileNotFoundException or DirectoryNotFoundException
                    or System.Management.Automation.DriveNotFoundException => ErrorCategory.ObjectNotFound,
                InvalidDataException or DecoderFallbackException => ErrorCategory.InvalidData,
                ArgumentException or NotSupportedException => ErrorCategory.InvalidArgument,
                _ => ErrorCategory.ReadError
            };
            WriteError(new ErrorRecord(exception, "AppExecLinkReadFailed", category, path));
        }
    }
}
