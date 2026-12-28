namespace Pscx.Commands.IO
{
    public sealed class FileTypeInfo
    {
        internal FileTypeInfo(string path, string type, string mimeType, string encoding = null, string linkTarget = null)
        {
            Path = path;
            Type = type;
            MimeType = mimeType;
            Encoding = encoding;
            LinkTarget = linkTarget;
        }

        public string Path { get; }
        public string Type { get; }
        public string MimeType { get; }
        public string Encoding { get; }
        public string LinkTarget { get; }
    }
}
