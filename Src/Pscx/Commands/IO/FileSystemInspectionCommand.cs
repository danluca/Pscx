using System;
using System.Collections.Generic;
using System.IO;
using System.Management.Automation;
using IOPath = System.IO.Path;

namespace Pscx.Commands.IO
{
    public abstract class FileSystemInspectionCommand : PSCmdlet
    {
        [Parameter(Mandatory = true, Position = 0, ParameterSetName = "Path",
            ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
        [ValidateNotNullOrEmpty]
        [SupportsWildcards]
        public string[] Path { get; set; }

        [Parameter(Mandatory = true, ParameterSetName = "LiteralPath",
            ValueFromPipelineByPropertyName = true)]
        [ValidateNotNullOrEmpty]
        [Alias("PSPath")]
        public string[] LiteralPath { get; set; }

        protected bool IsLiteral => ParameterSetName == "LiteralPath";

        protected sealed override void ProcessRecord()
        {
            foreach (string path in IsLiteral ? LiteralPath : Path)
            {
                if (Stopping)
                    return;

                ProcessInputPath(path);
            }
        }

        protected abstract void ProcessInputPath(string path);

        protected IReadOnlyList<string> GetFileSystemPaths(string path)
        {
            if (path.Contains('\0'))
                throw new ArgumentException("A filesystem path cannot contain a null character.", nameof(path));

            bool expand = !IsLiteral && WildcardPattern.ContainsWildcardCharacters(path);
            if (!expand || SessionState.Path.IsProviderQualified(path))
            {
                string input = IsLiteral || expand ? path : WildcardPattern.Unescape(path);
                string candidate = SessionState.Path.GetUnresolvedProviderPathFromPSPath(input,
                    out ProviderInfo provider, out _);
                EnsureFileSystem(provider);

                // A provider-qualified relative path bypasses the PSDrive and
                // can come back relative. Use PowerShell's filesystem location.
                if (!IOPath.IsPathFullyQualified(candidate))
                {
                    string location = SessionState.Path.CurrentFileSystemLocation.ProviderPath;
                    candidate = IOPath.GetFullPath(candidate.Length == 0 ? "." : candidate,
                        expand ? WildcardPattern.Escape(location) : location);
                }

                if (!expand)
                    return new[] { candidate };

                path = "FileSystem::" + candidate;
            }

            var paths = SessionState.Path.GetResolvedProviderPathFromPSPath(path, out ProviderInfo resolvedProvider);
            EnsureFileSystem(resolvedProvider);

            if (paths.Count == 0)
                throw new ItemNotFoundException($"No items match '{path}'.");

            return paths;
        }

        private static void EnsureFileSystem(ProviderInfo provider)
        {
            if (provider.Name != "FileSystem")
                throw new NotSupportedException("The path must use the FileSystem provider.");
        }

        protected static bool IsPathError(Exception exception) =>
            exception is IOException or UnauthorizedAccessException or ArgumentException
                or NotSupportedException or SessionStateException or ProviderInvocationException;

        protected void WritePathError(Exception exception, string errorId, string path)
        {
            var category = exception switch
            {
                ItemNotFoundException or FileNotFoundException or DirectoryNotFoundException
                    or System.Management.Automation.DriveNotFoundException => ErrorCategory.ObjectNotFound,
                UnauthorizedAccessException => ErrorCategory.PermissionDenied,
                ArgumentException or NotSupportedException => ErrorCategory.InvalidArgument,
                _ => ErrorCategory.ReadError
            };
            WriteError(new ErrorRecord(exception, errorId, category, path));
        }
    }
}
