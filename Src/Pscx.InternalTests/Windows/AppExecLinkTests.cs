using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.Versioning;
using System.Text;
using NUnit.Framework;
using Pscx.Win.Fwk.IO.Ntfs;

namespace PscxInternalTests.Windows
{
    [SupportedOSPlatform("windows")]
    public class AppExecLinkTests
    {
        private const uint AppExecLinkTag = 0x8000001B;

        [Test]
        public void ReturnsTheThirdStringUnchanged()
        {
            const string target = @"C:\Program Files\WindowsApps\App\café.exe";
            var data = MakeAliasData($"Package\0Application\0{target}\0Metadata\0");

            Assert.That(ReparsePointHelper.ParseAppExecLinkTarget(data), Is.EqualTo(target));
        }

        [Test]
        public void SkipsOtherReparseTags()
        {
            var data = MakeAliasData("Package\0Application\0Target\0");
            BinaryPrimitives.WriteUInt32LittleEndian(data, 0xA0000003);

            Assert.That(ReparsePointHelper.ParseAppExecLinkTarget(data), Is.Null);
        }

        [Test]
        public void RejectsATruncatedPayload()
        {
            var data = MakeAliasData("Package\0Application\0Target\0");

            Assert.That(() => ReparsePointHelper.ParseAppExecLinkTarget(data.AsSpan(0, data.Length - 1)),
                Throws.TypeOf<InvalidDataException>());
        }

        [TestCase("Package\0Application\0Target")]
        [TestCase("Package\0Application\0\0")]
        [TestCase("Package\0")]
        public void RejectsMissingOrUnterminatedTargets(string fields)
        {
            var data = MakeAliasData(fields);

            Assert.That(() => ReparsePointHelper.ParseAppExecLinkTarget(data), Throws.TypeOf<InvalidDataException>());
        }

        private static byte[] MakeAliasData(string fields)
        {
            var strings = Encoding.Unicode.GetBytes(fields);
            var data = new byte[12 + strings.Length];
            BinaryPrimitives.WriteUInt32LittleEndian(data, AppExecLinkTag);
            BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(4), checked((ushort)(4 + strings.Length)));
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(8), 3);
            strings.CopyTo(data, 12);
            return data;
        }
    }
}
