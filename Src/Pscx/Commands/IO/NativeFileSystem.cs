using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Pscx.Commands.IO
{
    internal enum UnixEntryType
    {
        RegularFile = 0x8000,
        Directory = 0x4000,
        SymbolicLink = 0xA000,
        Fifo = 0x1000,
        Socket = 0xC000,
        CharacterDevice = 0x2000,
        BlockDevice = 0x6000
    }

    internal static class NativeFileSystem
    {
        private const int AtCurrentDirectory = -100;
        private const int AtSymlinkNoFollow = 0x100;
        private const int AtEmptyPath = 0x1000;
        private const uint StatxType = 1;
        private const uint OpenExisting = 3;
        private const uint BackupSemantics = 0x02000000;
        private const uint VolumeNameGuid = 1;
        private const int ErrorPathNotFound = 3;

        internal static string ResolvePhysicalPath(string path)
        {
            if (OperatingSystem.IsWindows())
                return ResolveWindowsPath(path);
            if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS())
                throw new PlatformNotSupportedException();

            IntPtr result = RealPath(path, IntPtr.Zero);
            if (result == IntPtr.Zero)
                throw UnixError(path);

            try
            {
                return Marshal.PtrToStringUTF8(result);
            }
            finally
            {
                Free(result);
            }
        }

        private static string ResolveWindowsPath(string path)
        {
            const string devicePrefix = @"\\?\";
            const string uncPrefix = @"\\?\UNC\";

            path = Path.TrimEndingDirectorySeparator(path);
            string openPath = path;
            if (!path.StartsWith(devicePrefix, StringComparison.Ordinal))
            {
                openPath = path.StartsWith(@"\\", StringComparison.Ordinal)
                    ? uncPrefix + path[2..]
                    : devicePrefix + path;
            }

            using SafeFileHandle handle = CreateFile(openPath, 0,
                FileShare.ReadWrite | FileShare.Delete, IntPtr.Zero, OpenExisting,
                BackupSemantics, IntPtr.Zero);
            if (handle.IsInvalid)
                throw WindowsError(path);

            var buffer = new StringBuilder(512);
            uint volumeName = 0;
            while (true)
            {
                uint length = GetFinalPathNameByHandle(handle, buffer, (uint)buffer.Capacity, volumeName);
                if (length == 0)
                {
                    if (volumeName == 0 && Marshal.GetLastPInvokeError() == ErrorPathNotFound)
                    {
                        volumeName = VolumeNameGuid;
                        continue;
                    }
                    throw WindowsError(path);
                }

                if (length >= buffer.Capacity)
                {
                    buffer.EnsureCapacity(checked((int)length + 1));
                    continue;
                }

                string result = buffer.ToString();
                // Keep extended syntax for volume GUIDs and names that Win32
                // would otherwise normalize (including a trailing dot or space).
                if (volumeName == VolumeNameGuid || Array.Exists(result.Split('\\'),
                    part => part.EndsWith('.') || part.EndsWith(' ')))
                    return result;

                return result.StartsWith(uncPrefix, StringComparison.OrdinalIgnoreCase)
                    ? @"\\" + result[uncPrefix.Length..]
                    : result[devicePrefix.Length..];
            }
        }

        internal static UnixEntryType GetUnixEntryType(string path)
        {
            if (OperatingSystem.IsLinux())
                return GetLinuxEntryType(AtCurrentDirectory, path, AtSymlinkNoFollow);
            if (!OperatingSystem.IsMacOS())
                throw new PlatformNotSupportedException();

            int result = RuntimeInformation.ProcessArchitecture == Architecture.X64
                ? LStatMacX64(path, out MacStat status)
                : LStatMac(path, out status);
            return result == 0 ? EntryType(status.Mode) : throw UnixError(path);
        }

        internal static FileStream OpenUnixRegularFile(string path)
        {
            // Open without blocking on a FIFO or following a leaf link if the
            // directory entry changed after inspection. Check the opened handle.
            int flags = OperatingSystem.IsLinux()
                ? 0x800 | 0x80000 | (RuntimeInformation.ProcessArchitecture is Architecture.Arm or Architecture.Arm64
                    ? 0x8000 : 0x20000) // O_NONBLOCK | O_CLOEXEC | O_NOFOLLOW
                : 0x4 | 0x1000000 | 0x100;
            int descriptor = Open(path, flags);
            if (descriptor < 0)
                throw UnixError(path);

            var handle = new SafeFileHandle((IntPtr)descriptor, ownsHandle: true);
            try
            {
                UnixEntryType type;
                if (OperatingSystem.IsLinux())
                {
                    type = GetLinuxEntryType(descriptor, path, AtEmptyPath);
                }
                else
                {
                    int result = RuntimeInformation.ProcessArchitecture == Architecture.X64
                        ? FStatMacX64(descriptor, out MacStat status)
                        : FStatMac(descriptor, out status);
                    if (result != 0)
                        throw UnixError(path);
                    type = EntryType(status.Mode);
                }

                if (type != UnixEntryType.RegularFile)
                    throw new IOException($"'{path}' is no longer a regular file.");

                return new FileStream(handle, FileAccess.Read);
            }
            catch
            {
                handle.Dispose();
                throw;
            }
        }

        private static UnixEntryType GetLinuxEntryType(int descriptor, string path, int flags)
        {
            // Invoke the Linux ABI directly so the same fixed-size structure works
            // on glibc and musl, including systems without a libc statx wrapper.
            int call = RuntimeInformation.ProcessArchitecture switch
            {
                Architecture.X64 => 332,
                Architecture.X86 => 383,
                Architecture.Arm64 => 291,
                Architecture.Arm => 397,
                _ => throw new PlatformNotSupportedException("Linux filesystem entry inspection is unavailable on this architecture.")
            };
            string lookup = flags == AtEmptyPath ? "" : path;
            if (Statx(call, descriptor, lookup, flags, StatxType, out LinuxStatx status) != 0)
                throw UnixError(path);
            if ((status.Mask & StatxType) == 0)
                throw new IOException($"The filesystem did not report an entry type for '{path}'.");
            return EntryType(status.Mode);
        }

        private static UnixEntryType EntryType(ushort mode) => (UnixEntryType)(mode & 0xF000);

        private static Exception UnixError(string path)
        {
            int code = Marshal.GetLastPInvokeError();
            string message = $"{path}: {Marshal.GetPInvokeErrorMessage(code)}";
            return code switch
            {
                2 => new FileNotFoundException(message, path),
                1 or 13 => new UnauthorizedAccessException(message),
                20 => new DirectoryNotFoundException(message),
                _ => new IOException(message)
            };
        }

        private static Exception WindowsError(string path)
        {
            int code = Marshal.GetLastPInvokeError();
            var cause = new Win32Exception(code);
            string message = $"{path}: {cause.Message}";
            return code switch
            {
                2 => new FileNotFoundException(message, path, cause),
                ErrorPathNotFound or 267 => new DirectoryNotFoundException(message, cause),
                5 => new UnauthorizedAccessException(message, cause),
                _ => new IOException(message, cause)
            };
        }

        // Both structures reserve the full native buffer and expose only the fields we use.
        [StructLayout(LayoutKind.Explicit, Size = 256)]
        private struct LinuxStatx
        {
            [FieldOffset(0)] internal uint Mask;
            [FieldOffset(28)] internal ushort Mode;
        }

        [StructLayout(LayoutKind.Explicit, Size = 144)]
        private struct MacStat
        {
            [FieldOffset(4)] internal ushort Mode;
        }

        [DllImport("libc", EntryPoint = "realpath", SetLastError = true)]
        private static extern IntPtr RealPath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, IntPtr buffer);

        [DllImport("libc", EntryPoint = "free")]
        private static extern void Free(IntPtr pointer);

        [DllImport("libc", EntryPoint = "open", SetLastError = true)]
        private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);

        [DllImport("libc", EntryPoint = "syscall", SetLastError = true)]
        private static extern nint Statx(nint number, nint descriptor,
            [MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint flags, nuint mask, out LinuxStatx status);

        [DllImport("libSystem.B.dylib", EntryPoint = "lstat", SetLastError = true)]
        private static extern int LStatMac([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out MacStat status);

        [DllImport("libSystem.B.dylib", EntryPoint = "lstat$INODE64", SetLastError = true)]
        private static extern int LStatMacX64([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out MacStat status);

        [DllImport("libSystem.B.dylib", EntryPoint = "fstat", SetLastError = true)]
        private static extern int FStatMac(int descriptor, out MacStat status);

        [DllImport("libSystem.B.dylib", EntryPoint = "fstat$INODE64", SetLastError = true)]
        private static extern int FStatMacX64(int descriptor, out MacStat status);

        [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode,
            ExactSpelling = true, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(string path, uint access, FileShare share,
            IntPtr security, uint disposition, uint flags, IntPtr template);

        [DllImport("kernel32.dll", EntryPoint = "GetFinalPathNameByHandleW", CharSet = CharSet.Unicode,
            ExactSpelling = true, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandle(SafeFileHandle handle, StringBuilder path,
            uint length, uint flags);
    }
}
