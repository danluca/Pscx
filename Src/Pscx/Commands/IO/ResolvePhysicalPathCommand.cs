using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Management.Automation;
using System.Text.RegularExpressions;
using IOPath = System.IO.Path;

namespace Pscx.Commands.IO
{
    [Cmdlet(VerbsDiagnostic.Resolve, PscxNouns.PhysicalPath, DefaultParameterSetName = "Path")]
    [OutputType(typeof(string))]
    [Description("Resolves existing filesystem paths to their absolute physical locations.")]
    public sealed class ResolvePhysicalPathCommand : FileSystemInspectionCommand
    {
        // A dot component may start a path, follow a separator, or directly
        // follow a PowerShell provider or drive qualifier.
        private static readonly Regex DotComponent = new(
            @"(?:(?<=[/\\])|^(?:(?:[^:/\\]+\\)?[^:/\\]+::)?(?:[^:/\\]+:)?)(?<dot>\.{1,2})(?=[/\\]|$)");

        protected override void ProcessInputPath(string path)
        {
            var pending = new Queue<string>();
            pending.Enqueue(path);
            while (!Stopping && pending.TryDequeue(out string candidate))
                ResolveNextComponent(candidate, path, pending);
        }

        private void ResolveNextComponent(string path, string originalPath, Queue<string> pending)
        {
            // The PowerShell provider collapses dot components before consulting the
            // filesystem. Resolve the prefix first so link/.. uses the target's parent.
            Group dot = DotComponent.Match(path).Groups["dot"];

            string prefix = dot.Success ? path[..dot.Index] : path;
            IReadOnlyList<string> candidates;
            try
            {
                candidates = GetFileSystemPaths(prefix.Length == 0 ? "." : prefix);
            }
            catch (Exception exception) when (IsPathError(exception))
            {
                WritePathError(exception, "PhysicalPathResolutionFailed", originalPath);
                return;
            }

            foreach (string candidate in candidates)
            {
                if (Stopping)
                    return;

                string physicalPath;
                try
                {
                    physicalPath = NativeFileSystem.ResolvePhysicalPath(candidate);
                    if ((dot.Success || path.EndsWith('/') || path.EndsWith('\\'))
                        && !File.GetAttributes(physicalPath).HasFlag(FileAttributes.Directory))
                    {
                        throw new DirectoryNotFoundException($"'{candidate}' is not a directory.");
                    }
                }
                catch (Exception exception) when (IsPathError(exception))
                {
                    WritePathError(exception, "PhysicalPathResolutionFailed", originalPath);
                    continue;
                }

                if (dot.Success && dot.Length == 2)
                    physicalPath = IOPath.GetDirectoryName(physicalPath) ?? physicalPath;

                string suffix = dot.Success ? path[(dot.Index + dot.Length)..].TrimStart('/', '\\') : "";
                if (suffix.Length == 0)
                {
                    WriteObject(physicalPath);
                    continue;
                }

                string basePath = IsLiteral ? physicalPath : WildcardPattern.Escape(physicalPath);
                pending.Enqueue("FileSystem::" + IOPath.Join(basePath, suffix));
            }
        }
    }
}
