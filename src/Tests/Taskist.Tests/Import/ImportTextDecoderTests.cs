using System.Text;
using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class ImportTextDecoderTests
{
    [Fact]
    public void Decode_Utf8WithBom_DropsTheBom()
    {
        var data = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.UTF8.GetBytes("déjà")).ToArray();

        Assert.Equal("déjà", ImportTextDecoder.Decode(data));
    }

    [Fact]
    public void Decode_Utf16LittleEndianWithBom()
    {
        var data = new byte[] { 0xFF, 0xFE }.Concat(Encoding.Unicode.GetBytes("Título")).ToArray();

        Assert.Equal("Título", ImportTextDecoder.Decode(data));
    }

    [Fact]
    public void Decode_InvalidUtf8_FallsBackToLatin1()
    {
        var data = Encoding.Latin1.GetBytes("café");

        Assert.Equal("café", ImportTextDecoder.Decode(data));
    }
}
