using System;
using System.Text;
using Fm27LeagueTeamReports;
using Xunit;

namespace Fm27LeagueTeamReports.Tests;

public class TopMenuFontTests
{
    [Fact]
    public void PixelSize_MatchesTheClubRowFont()
    {
        Assert.Equal(16, TopMenuFont.PixelSize(20));
        Assert.Equal(20, TopMenuFont.PixelSize(25));
        Assert.Equal(12, TopMenuFont.PixelSize(10));
    }

    [Fact]
    public void IsSfnt_RecognisesTrueTypeAndOpenType()
    {
        Assert.True(TopMenuFont.IsSfnt(new byte[] { 0x00, 0x01, 0x00, 0x00 }, 0));
        Assert.True(TopMenuFont.IsSfnt(new byte[] { (byte)'O', (byte)'T', (byte)'T', (byte)'O' }, 0));
        Assert.False(TopMenuFont.IsSfnt(new byte[] { 0x00, 0x00, 0x00, 0x00 }, 0));
    }

    [Fact]
    public void ExtractUniverseFont_ReadsTheNamedFaceFromABundle()
    {
        var font = MinimalFont("FM Universe");
        var bundle = UncompressedUnityFs(font);
        var extracted = MenuFontBundle.ExtractUniverseFont(bundle);
        Assert.NotNull(extracted);
        Assert.Equal("FM Universe", MenuFontBundle.ReadFaceName(extracted!));
    }

    private static byte[] MinimalFont(string family)
    {
        var nameBytes = Encoding.BigEndianUnicode.GetBytes(family);
        var nameTable = new byte[6 + 12 + nameBytes.Length];
        WriteU16(nameTable, 2, 1);
        WriteU16(nameTable, 4, 18);
        WriteU16(nameTable, 6, 3);
        WriteU16(nameTable, 8, 1);
        WriteU16(nameTable, 10, 0x409);
        WriteU16(nameTable, 12, 1);
        WriteU16(nameTable, 14, (ushort)nameBytes.Length);
        WriteU16(nameTable, 16, 0);
        Buffer.BlockCopy(nameBytes, 0, nameTable, 18, nameBytes.Length);

        var tables = new[] { "cmap", "glyf", "head", "name" };
        var font = new byte[12 + (tables.Length * 16) + 16 + 16 + 16 + nameTable.Length];
        font[1] = 1;
        WriteU16(font, 4, (ushort)tables.Length);
        var offset = 12 + (tables.Length * 16);
        for (var i = 0; i < tables.Length; i++)
        {
            var entry = 12 + (i * 16);
            var tag = Encoding.ASCII.GetBytes(tables[i]);
            Buffer.BlockCopy(tag, 0, font, entry, 4);
            var length = tables[i] == "name" ? nameTable.Length : 16;
            WriteI32(font, entry + 8, offset);
            WriteI32(font, entry + 12, length);
            if (tables[i] == "name")
            {
                Buffer.BlockCopy(nameTable, 0, font, offset, nameTable.Length);
            }

            offset += length;
        }

        return font;
    }

    private static byte[] UncompressedUnityFs(byte[] payload)
    {
        var info = new byte[16 + 4 + 10 + 4];
        WriteI32(info, 16, 1);
        WriteI32(info, 20, payload.Length);
        WriteI32(info, 24, payload.Length);
        WriteU16(info, 28, 0);
        WriteI32(info, 30, 0);

        var header = new System.Collections.Generic.List<byte>();
        header.AddRange(Encoding.ASCII.GetBytes("UnityFS"));
        header.Add(0);
        WriteI32To(header, 8);
        header.AddRange(Encoding.ASCII.GetBytes("5.x.x"));
        header.Add(0);
        header.AddRange(Encoding.ASCII.GetBytes("2022.3.0f1"));
        header.Add(0);
        var sizeIndex = header.Count;
        for (var i = 0; i < 8; i++)
        {
            header.Add(0);
        }

        WriteI32To(header, info.Length);
        WriteI32To(header, info.Length);
        WriteI32To(header, 0x40);
        while (header.Count % 16 != 0)
        {
            header.Add(0);
        }

        header.AddRange(info);
        header.AddRange(payload);
        var bundle = header.ToArray();
        WriteI64(bundle, sizeIndex, bundle.Length);
        return bundle;
    }

    private static void WriteU16(byte[] data, int offset, ushort value)
    {
        data[offset] = (byte)(value >> 8);
        data[offset + 1] = (byte)value;
    }

    private static void WriteI32(byte[] data, int offset, int value)
    {
        data[offset] = (byte)(value >> 24);
        data[offset + 1] = (byte)(value >> 16);
        data[offset + 2] = (byte)(value >> 8);
        data[offset + 3] = (byte)value;
    }

    private static void WriteI64(byte[] data, int offset, long value)
    {
        for (var i = 0; i < 8; i++)
        {
            data[offset + i] = (byte)(value >> (56 - (i * 8)));
        }
    }

    private static void WriteI32To(System.Collections.Generic.List<byte> data, int value)
    {
        data.Add((byte)(value >> 24));
        data.Add((byte)(value >> 16));
        data.Add((byte)(value >> 8));
        data.Add((byte)value);
    }
}
