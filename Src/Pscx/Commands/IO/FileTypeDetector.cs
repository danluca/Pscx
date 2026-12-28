using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace Pscx.Commands.IO
{
    internal static class FileTypeDetector
    {
        private const int SampleSize = 8192;
        private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private static readonly (Encoding Encoding, string Name)[] BomEncodings =
        {
            (new UTF32Encoding(false, true, true), "UTF-32LE"),
            (new UTF32Encoding(true, true, true), "UTF-32BE"),
            (new UnicodeEncoding(false, true, true), "UTF-16LE"),
            (new UnicodeEncoding(true, true, true), "UTF-16BE"),
            (new UTF8Encoding(true, true), "UTF-8")
        };

        internal static FileTypeInfo Detect(string path)
        {
            FileTypeInfo entry = OperatingSystem.IsWindows() ? DetectWindowsEntry(path) : DetectUnixEntry(path);
            if (entry != null)
                return entry;

            using FileStream stream = OperatingSystem.IsWindows()
                ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)
                : NativeFileSystem.OpenUnixRegularFile(path);

            if (!stream.CanSeek)
                return new FileTypeInfo(path, "Special file", "application/octet-stream");

            // One extra byte tells the decoder whether its last character may be incomplete.
            Span<byte> buffer = stackalloc byte[SampleSize + 1];
            int count = stream.ReadAtLeast(buffer, buffer.Length, false);
            return DetectContent(path, buffer[..Math.Min(count, SampleSize)], count <= SampleSize);
        }

        private static FileTypeInfo DetectWindowsEntry(string path)
        {
            FileAttributes attributes = File.GetAttributes(path);
            if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                string target = new FileInfo(path).LinkTarget;
                return target == null
                    ? new FileTypeInfo(path, "Reparse point", "application/octet-stream")
                    : new FileTypeInfo(path, "Symbolic link or junction", "inode/symlink", linkTarget: target);
            }

            if (attributes.HasFlag(FileAttributes.Directory))
                return new FileTypeInfo(path, "Directory", "inode/directory");
            if (attributes.HasFlag(FileAttributes.Device))
                return new FileTypeInfo(path, "Device", "application/octet-stream");
            return null;
        }

        private static FileTypeInfo DetectUnixEntry(string path) => NativeFileSystem.GetUnixEntryType(path) switch
        {
            UnixEntryType.RegularFile => null,
            UnixEntryType.Directory => new FileTypeInfo(path, "Directory", "inode/directory"),
            UnixEntryType.SymbolicLink => new FileTypeInfo(path, "Symbolic link", "inode/symlink",
                linkTarget: new FileInfo(path).LinkTarget),
            UnixEntryType.Fifo => new FileTypeInfo(path, "FIFO", "inode/fifo"),
            UnixEntryType.Socket => new FileTypeInfo(path, "Socket", "inode/socket"),
            UnixEntryType.CharacterDevice => new FileTypeInfo(path, "Character device", "inode/chardevice"),
            UnixEntryType.BlockDevice => new FileTypeInfo(path, "Block device", "inode/blockdevice"),
            _ => new FileTypeInfo(path, "Special file", "application/octet-stream")
        };

        private static FileTypeInfo DetectContent(string path, ReadOnlySpan<byte> data, bool complete)
        {
            if (data.IsEmpty)
                return new FileTypeInfo(path, "Empty", "application/x-empty");

            var signature = MatchSignature(data);
            if (signature != null)
                return new FileTypeInfo(path, signature.Value.Type, signature.Value.Mime);

            Encoding encoding = StrictUtf8;
            string encodingName = null;
            foreach (var bom in BomEncodings)
            {
                if (!data.StartsWith(bom.Encoding.Preamble))
                    continue;
                encoding = bom.Encoding;
                encodingName = bom.Name;
                data = data[bom.Encoding.Preamble.Length..];
                break;
            }

            try
            {
                Span<char> text = stackalloc char[data.Length];
                int count = encoding.GetDecoder().GetChars(data, text, flush: complete);
                bool ascii = true;
                foreach (char character in text[..count])
                {
                    if (char.IsControl(character) && character is not ('\t' or '\n' or '\r' or '\f' or '\v'))
                        return Binary(path);
                    ascii &= character <= 0x7F;
                }

                encodingName ??= ascii ? "ASCII" : "UTF-8";
                var prefix = (ReadOnlySpan<char>)text[..count];
                if (prefix.StartsWith("#!", StringComparison.Ordinal))
                    return new FileTypeInfo(path, "Script with shebang", "text/plain", encodingName);
                if (prefix.TrimStart().StartsWith("<?xml ", StringComparison.Ordinal))
                    return new FileTypeInfo(path, "XML", "application/xml", encodingName);
                return new FileTypeInfo(path, "Text", "text/plain", encodingName);
            }
            catch (DecoderFallbackException)
            {
                return Binary(path);
            }
        }

        private static FileTypeInfo Binary(string path) =>
            new FileTypeInfo(path, "Binary data", "application/octet-stream");

        private static (string Type, string Mime)? MatchSignature(ReadOnlySpan<byte> data)
        {
            if (data.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
                return ("PNG image", "image/png");
            if (data.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }))
                return ("JPEG image", "image/jpeg");
            if (data.StartsWith("GIF87a"u8) || data.StartsWith("GIF89a"u8))
                return ("GIF image", "image/gif");
            if (data.StartsWith(new byte[] { 0x49, 0x49, 0x2A, 0 }) ||
                data.StartsWith(new byte[] { 0x4D, 0x4D, 0, 0x2A }))
                return ("TIFF image", "image/tiff");
            if (data.Length >= 12 && data.StartsWith("RIFF"u8))
            {
                if (data[8..].StartsWith("WEBP"u8))
                    return ("WebP image", "image/webp");
                if (data[8..].StartsWith("WAVE"u8))
                    return ("WAVE audio", "audio/wav");
                if (data[8..].StartsWith("AVI "u8))
                    return ("AVI video", "video/x-msvideo");
            }
            if (data.StartsWith("fLaC"u8))
                return ("FLAC audio", "audio/flac");
            if (data.StartsWith("OggS\0"u8))
                return ("Ogg container", "application/ogg");
            if (data.StartsWith("%PDF-"u8))
                return ("PDF document", "application/pdf");
            if (data.StartsWith("SQLite format 3\0"u8))
                return ("SQLite database", "application/vnd.sqlite3");
            if (data.StartsWith("PK\u0003\u0004"u8) || data.StartsWith("PK\u0005\u0006"u8))
                return ("ZIP archive", "application/zip");
            if (data.StartsWith(new byte[] { 0x1F, 0x8B, 0x08 }))
                return ("Gzip compressed data", "application/gzip");
            if (data.StartsWith(new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C }))
                return ("7-Zip archive", "application/x-7z-compressed");
            if (data.StartsWith(new byte[] { 0xFD, 0x37, 0x7A, 0x58, 0x5A, 0 }))
                return ("XZ compressed data", "application/x-xz");
            if (data.StartsWith("Rar!\u001a\u0007\0"u8) || data.StartsWith("Rar!\u001a\u0007\u0001\0"u8))
                return ("RAR archive", "application/vnd.rar");
            if (data.Length >= 512 && (data[257..].StartsWith("ustar\0"u8) || data[257..].StartsWith("ustar "u8)))
                return ("Tar archive", "application/x-tar");
            if (data.StartsWith("\u007fELF"u8))
                return ("ELF binary", "application/x-elf");
            if (data.StartsWith("\0asm\u0001\0\0\0"u8))
                return ("WebAssembly binary", "application/wasm");
            if (data.Length >= 4 && BinaryPrimitives.ReadUInt32BigEndian(data)
                is 0xFEEDFACE or 0xFEEDFACF or 0xCEFAEDFE or 0xCFFAEDFE)
                return ("Mach-O binary", "application/x-mach-binary");
            if (data.Length >= 64 && data.StartsWith("MZ"u8))
            {
                int offset = BinaryPrimitives.ReadInt32LittleEndian(data[60..]);
                if (offset >= 64 && offset <= data.Length - 4 && data[offset..].StartsWith("PE\0\0"u8))
                    return ("Windows PE binary", "application/vnd.microsoft.portable-executable");
            }

            return null;
        }
    }
}
