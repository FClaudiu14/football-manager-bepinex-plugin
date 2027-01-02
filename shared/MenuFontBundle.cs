using System;
using System.IO;
using System.Text;

namespace Fm27LeagueTeamReports;

internal static class MenuFontBundle
{
    public static byte[]? ExtractUniverseFont(byte[] bundle)
    {
        var raw = UnityFs.Unpack(bundle) ?? bundle;
        byte[]? named = null;
        byte[]? any = null;
        for (var i = 0; i < raw.Length - 12; i++)
        {
            if (!TopMenuFont.IsSfnt(raw, i))
            {
                continue;
            }

            var font = SliceFont(raw, i);
            if (font == null)
            {
                continue;
            }

            any ??= font;
            var face = ReadFaceName(font);
            if (face.IndexOf("Universe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                face.IndexOf("FMUniverse", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                named = font;
                break;
            }

            i += Math.Max(0, font.Length - 1);
        }

        return named ?? any;
    }

    public static byte[]? SliceFont(byte[] data, int offset)
    {
        if (offset + 12 > data.Length)
        {
            return null;
        }

        var tables = ReadU16(data, offset + 4);
        if (tables < 4 || tables > 64)
        {
            return null;
        }

        var end = offset + 12 + (tables * 16);
        if (end > data.Length)
        {
            return null;
        }

        for (var i = 0; i < tables; i++)
        {
            var entry = offset + 12 + (i * 16);
            var tableOffset = ReadI32(data, entry + 8);
            var tableLength = ReadI32(data, entry + 12);
            if (tableOffset < 0 || tableLength < 0)
            {
                return null;
            }

            var tableEnd = offset + tableOffset + tableLength;
            if (tableEnd > data.Length)
            {
                return null;
            }

            if (tableEnd > end)
            {
                end = tableEnd;
            }
        }

        var length = end - offset;
        if (length < 12 || offset + length > data.Length)
        {
            return null;
        }

        var font = new byte[length];
        Buffer.BlockCopy(data, offset, font, 0, length);
        return font;
    }

    public static string ReadFaceName(byte[] font)
    {
        try
        {
            var tables = ReadU16(font, 4);
            var nameOffset = -1;
            var nameLength = 0;
            for (var i = 0; i < tables; i++)
            {
                var entry = 12 + (i * 16);
                if (entry + 16 > font.Length)
                {
                    return "";
                }

                if (font[entry] == (byte)'n' && font[entry + 1] == (byte)'a' && font[entry + 2] == (byte)'m' && font[entry + 3] == (byte)'e')
                {
                    nameOffset = ReadI32(font, entry + 8);
                    nameLength = ReadI32(font, entry + 12);
                    break;
                }
            }

            if (nameOffset < 0 || nameOffset + nameLength > font.Length)
            {
                return "";
            }

            var count = ReadU16(font, nameOffset + 2);
            var stringOffset = nameOffset + ReadU16(font, nameOffset + 4);
            string? family = null;
            string? full = null;
            for (var i = 0; i < count; i++)
            {
                var rec = nameOffset + 6 + (i * 12);
                if (rec + 12 > font.Length)
                {
                    break;
                }

                var platform = ReadU16(font, rec);
                var nameId = ReadU16(font, rec + 6);
                var length = ReadU16(font, rec + 8);
                var offset = stringOffset + ReadU16(font, rec + 10);
                if (offset < 0 || offset + length > font.Length)
                {
                    continue;
                }

                var text = platform == 0 || platform == 3
                    ? Encoding.BigEndianUnicode.GetString(font, offset, length)
                    : Encoding.ASCII.GetString(font, offset, length);
                if (nameId == 1 && family == null)
                {
                    family = text;
                }
                else if (nameId == 4 && full == null)
                {
                    full = text;
                }
            }

            return family ?? full ?? "";
        }
        catch (Exception)
        {
            return "";
        }
    }

    private static ushort ReadU16(byte[] data, int offset)
    {
        return (ushort)((data[offset] << 8) | data[offset + 1]);
    }

    private static int ReadI32(byte[] data, int offset)
    {
        return (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
    }
}

internal static class UnityFs
{
    public static byte[]? Unpack(byte[] bundle)
    {
        if (bundle == null || bundle.Length < 16)
        {
            return null;
        }

        var signature = Encoding.ASCII.GetString(bundle, 0, Math.Min(7, bundle.Length));
        if (signature != "UnityFS")
        {
            return bundle;
        }

        try
        {
            return ReadUnityFs(bundle);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static byte[] ReadUnityFs(byte[] bundle)
    {
        var offset = 0;
        ReadCString(bundle, ref offset);
        var version = ReadI32(bundle, ref offset);
        ReadCString(bundle, ref offset);
        ReadCString(bundle, ref offset);
        var size = ReadI64(bundle, ref offset);
        var compressedInfo = ReadI32(bundle, ref offset);
        var uncompressedInfo = ReadI32(bundle, ref offset);
        var flags = ReadI32(bundle, ref offset);

        if (version >= 7)
        {
            offset = Align16(offset);
        }

        var infoOffset = offset;
        if ((flags & 0x80) != 0)
        {
            var fileSize = size > 0 && size <= bundle.Length ? (int)size : bundle.Length;
            infoOffset = fileSize - compressedInfo;
        }

        var info = Decompress(bundle, infoOffset, compressedInfo, uncompressedInfo, flags & 0x3F);
        var infoPos = 16;
        var blockCount = ReadI32(info, ref infoPos);
        var blocks = new (int Uncompressed, int Compressed, int Flags)[blockCount];
        for (var i = 0; i < blockCount; i++)
        {
            var uncompressed = ReadI32(info, ref infoPos);
            var compressed = ReadI32(info, ref infoPos);
            var blockFlags = ReadU16(info, ref infoPos);
            blocks[i] = (uncompressed, compressed, blockFlags);
        }

        var dataOffset = (flags & 0x80) != 0 ? offset : offset + compressedInfo;
        if ((flags & 0x200) != 0)
        {
            dataOffset = Align16(dataOffset);
        }

        using var output = new MemoryStream();
        for (var i = 0; i < blocks.Length; i++)
        {
            var block = blocks[i];
            var unpacked = Decompress(bundle, dataOffset, block.Compressed, block.Uncompressed, block.Flags & 0x3F);
            output.Write(unpacked, 0, unpacked.Length);
            dataOffset += block.Compressed;
        }

        return output.ToArray();
    }

    private static byte[] Decompress(byte[] data, int offset, int compressed, int uncompressed, int mode)
    {
        if (offset < 0 || compressed < 0 || uncompressed < 0 || offset + compressed > data.Length)
        {
            throw new InvalidDataException("UnityFS block is outside the bundle.");
        }

        if (mode == 0)
        {
            var raw = new byte[compressed];
            Buffer.BlockCopy(data, offset, raw, 0, compressed);
            return raw;
        }

        if (mode == 1)
        {
            return LzmaDecode(data, offset, compressed, uncompressed);
        }

        if (mode == 2 || mode == 3)
        {
            return Lz4Decode(data, offset, compressed, uncompressed);
        }

        throw new InvalidDataException("Unsupported UnityFS compression.");
    }

    private static byte[] LzmaDecode(byte[] src, int srcOffset, int srcLength, int dstLength)
    {
        if (srcLength < 5)
        {
            throw new InvalidDataException("LZMA block is too small.");
        }

        var decoder = new LzmaDecoder();
        var props = new byte[5];
        Buffer.BlockCopy(src, srcOffset, props, 0, 5);
        decoder.SetDecoderProperties(props);
        var dst = new byte[dstLength];
        using var input = new MemoryStream(src, srcOffset + 5, srcLength - 5, false);
        using var output = new MemoryStream(dst, true);
        decoder.Code(input, output, srcLength - 5, dstLength);
        return dst;
    }

    private static byte[] Lz4Decode(byte[] src, int srcOffset, int srcLength, int dstLength)
    {
        var dst = new byte[dstLength];
        var s = srcOffset;
        var sEnd = srcOffset + srcLength;
        var d = 0;
        while (s < sEnd)
        {
            var token = src[s++];
            var literal = token >> 4;
            if (literal == 15)
            {
                int extra;
                do
                {
                    if (s >= sEnd)
                    {
                        throw new InvalidDataException("LZ4 literal length is truncated.");
                    }

                    extra = src[s++];
                    literal += extra;
                } while (extra == 255);
            }

            if (s + literal > sEnd || d + literal > dstLength)
            {
                throw new InvalidDataException("LZ4 literal is truncated.");
            }

            Buffer.BlockCopy(src, s, dst, d, literal);
            s += literal;
            d += literal;
            if (s >= sEnd)
            {
                break;
            }

            if (s + 2 > sEnd)
            {
                throw new InvalidDataException("LZ4 match offset is truncated.");
            }

            var matchOffset = src[s] | (src[s + 1] << 8);
            s += 2;
            var match = (token & 15) + 4;
            if ((token & 15) == 15)
            {
                int extra;
                do
                {
                    if (s >= sEnd)
                    {
                        throw new InvalidDataException("LZ4 match length is truncated.");
                    }

                    extra = src[s++];
                    match += extra;
                } while (extra == 255);
            }

            if (matchOffset <= 0 || d - matchOffset < 0 || d + match > dstLength)
            {
                throw new InvalidDataException("LZ4 match is outside the output.");
            }

            var m = d - matchOffset;
            for (var i = 0; i < match; i++)
            {
                dst[d++] = dst[m++];
            }
        }

        return dst;
    }

    private static int Align16(int offset)
    {
        return (offset + 15) & ~15;
    }

    private static string ReadCString(byte[] data, ref int offset)
    {
        var start = offset;
        while (offset < data.Length && data[offset] != 0)
        {
            offset++;
        }

        var text = Encoding.UTF8.GetString(data, start, offset - start);
        if (offset < data.Length)
        {
            offset++;
        }

        return text;
    }

    private static int ReadI32(byte[] data, ref int offset)
    {
        var value = (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
        offset += 4;
        return value;
    }

    private static long ReadI64(byte[] data, ref int offset)
    {
        long value = 0;
        for (var i = 0; i < 8; i++)
        {
            value = (value << 8) | data[offset + i];
        }

        offset += 8;
        return value;
    }

    private static ushort ReadU16(byte[] data, ref int offset)
    {
        var value = (ushort)((data[offset] << 8) | data[offset + 1]);
        offset += 2;
        return value;
    }
}

// Compact LZMA decoder for UnityFS blocks. Unity stores 5 property bytes, then the compressed stream.
internal sealed class LzmaDecoder
{
    private const int NumStates = 12;
    private readonly BitDecoder[] _isMatch = new BitDecoder[NumStates << 4];
    private readonly BitDecoder[] _isRep = new BitDecoder[NumStates];
    private readonly BitDecoder[] _isRepG0 = new BitDecoder[NumStates];
    private readonly BitDecoder[] _isRepG1 = new BitDecoder[NumStates];
    private readonly BitDecoder[] _isRepG2 = new BitDecoder[NumStates];
    private readonly BitDecoder[] _isRep0Long = new BitDecoder[NumStates << 4];
    private readonly BitTreeDecoder[] _posSlot = { new BitTreeDecoder(6), new BitTreeDecoder(6), new BitTreeDecoder(6), new BitTreeDecoder(6) };
    private readonly BitDecoder[] _posDecoders = new BitDecoder[114];
    private readonly BitTreeDecoder _posAlign = new BitTreeDecoder(4);
    private readonly LenDecoder _len = new LenDecoder();
    private readonly LenDecoder _repLen = new LenDecoder();
    private readonly LiteralDecoder _literal = new LiteralDecoder();
    private readonly RangeDecoder _range = new RangeDecoder();
    private readonly OutWindow _out = new OutWindow();
    private uint _dictSize;
    private bool _propsSet;

    public LzmaDecoder()
    {
        for (var i = 0; i < _isMatch.Length; i++)
        {
            _isMatch[i] = new BitDecoder();
        }

        for (var i = 0; i < NumStates; i++)
        {
            _isRep[i] = new BitDecoder();
            _isRepG0[i] = new BitDecoder();
            _isRepG1[i] = new BitDecoder();
            _isRepG2[i] = new BitDecoder();
        }

        for (var i = 0; i < _isRep0Long.Length; i++)
        {
            _isRep0Long[i] = new BitDecoder();
        }

        for (var i = 0; i < _posDecoders.Length; i++)
        {
            _posDecoders[i] = new BitDecoder();
        }
    }

    public void SetDecoderProperties(byte[] properties)
    {
        var d = properties[0];
        var lc = d % 9;
        d /= 9;
        var lp = d % 5;
        var pb = d / 5;
        _dictSize = 0;
        for (var i = 0; i < 4; i++)
        {
            _dictSize |= (uint)properties[1 + i] << (i * 8);
        }

        _literal.Create(lp, lc);
        _len.Create(1 << pb);
        _repLen.Create(1 << pb);
        _propsSet = true;
    }

    public void Code(Stream inStream, Stream outStream, long inSize, long outSize)
    {
        if (!_propsSet)
        {
            throw new InvalidDataException("LZMA properties were not set.");
        }

        _range.Init(inStream);
        _out.Create(_dictSize > 4096 ? _dictSize : 4096);
        _out.Init(outStream);
        _out.SetLimit(outSize);

        for (var i = 0; i < _isMatch.Length; i++)
        {
            _isMatch[i].Init();
        }

        for (var i = 0; i < NumStates; i++)
        {
            _isRep[i].Init();
            _isRepG0[i].Init();
            _isRepG1[i].Init();
            _isRepG2[i].Init();
        }

        for (var i = 0; i < _isRep0Long.Length; i++)
        {
            _isRep0Long[i].Init();
        }

        for (var i = 0; i < _posDecoders.Length; i++)
        {
            _posDecoders[i].Init();
        }

        _literal.Init();
        _len.Init();
        _repLen.Init();
        _posAlign.Init();
        for (var i = 0; i < 4; i++)
        {
            _posSlot[i].Init();
        }

        uint state = 0;
        uint rep0 = 0, rep1 = 0, rep2 = 0, rep3 = 0;
        ulong nowPos = 0;
        byte prevByte = 0;
        while (outSize < 0 || (long)nowPos < outSize)
        {
            var posState = (uint)nowPos & _len.PosMask;
            if (_isMatch[(state << 4) + posState].Decode(_range) == 0)
            {
                var lit = _literal.Decode(_range, (uint)nowPos, prevByte);
                _out.PutByte(lit);
                prevByte = lit;
                state = state < 4 ? 0u : state < 10 ? state - 3 : state - 6;
                nowPos++;
                continue;
            }

            uint len;
            if (_isRep[state].Decode(_range) == 1)
            {
                if (_isRepG0[state].Decode(_range) == 0)
                {
                    if (_isRep0Long[(state << 4) + posState].Decode(_range) == 0)
                    {
                        state = state < 7 ? 9u : 11u;
                        prevByte = _out.GetByte(rep0);
                        _out.PutByte(prevByte);
                        nowPos++;
                        continue;
                    }
                }
                else
                {
                    uint dist;
                    if (_isRepG1[state].Decode(_range) == 0)
                    {
                        dist = rep1;
                    }
                    else
                    {
                        if (_isRepG2[state].Decode(_range) == 0)
                        {
                            dist = rep2;
                        }
                        else
                        {
                            dist = rep3;
                            rep3 = rep2;
                        }

                        rep2 = rep1;
                    }

                    rep1 = rep0;
                    rep0 = dist;
                }

                len = _repLen.Decode(_range, posState) + 2;
                state = state < 7 ? 8u : 11u;
            }
            else
            {
                rep3 = rep2;
                rep2 = rep1;
                rep1 = rep0;
                len = _len.Decode(_range, posState) + 2;
                state = state < 7 ? 7u : 10u;
                var posSlot = _posSlot[len - 2 < 4 ? len - 2 : 3].Decode(_range);
                if (posSlot >= 4)
                {
                    var numDirectBits = (int)((posSlot >> 1) - 1);
                    rep0 = (2 | (posSlot & 1)) << numDirectBits;
                    if (posSlot < 14)
                    {
                        rep0 += BitTreeDecoder.ReverseDecode(_posDecoders, rep0 - posSlot - 1, _range, numDirectBits);
                    }
                    else
                    {
                        rep0 += _range.DecodeDirectBits(numDirectBits - 4) << 4;
                        rep0 += _posAlign.ReverseDecode(_range);
                    }
                }
                else
                {
                    rep0 = posSlot;
                }
            }

            if (rep0 >= nowPos || rep0 >= _dictSize && _dictSize > 0)
            {
                if (rep0 == 0xFFFFFFFF)
                {
                    break;
                }

                throw new InvalidDataException("LZMA distance is invalid.");
            }

            _out.CopyBlock(rep0, len);
            nowPos += len;
            prevByte = _out.GetByte(0);
        }

        _out.Flush();
        _ = inSize;
    }

    private struct BitDecoder
    {
        private const int NumBitModelTotalBits = 11;
        private const uint BitModelTotal = 1u << NumBitModelTotalBits;
        private const int NumMoveBits = 5;
        private uint _prob;

        public void Init()
        {
            _prob = BitModelTotal >> 1;
        }

        public uint Decode(RangeDecoder range)
        {
            var newBound = (range.Range >> NumBitModelTotalBits) * _prob;
            if (range.Code < newBound)
            {
                range.Range = newBound;
                _prob += (BitModelTotal - _prob) >> NumMoveBits;
                if (range.Range < 0x1000000)
                {
                    range.Normalize();
                }

                return 0;
            }

            range.Range -= newBound;
            range.Code -= newBound;
            _prob -= _prob >> NumMoveBits;
            if (range.Range < 0x1000000)
            {
                range.Normalize();
            }

            return 1;
        }
    }

    private struct BitTreeDecoder
    {
        private readonly BitDecoder[] _models;
        private readonly int _numBits;

        public BitTreeDecoder(int numBits)
        {
            _numBits = numBits;
            _models = new BitDecoder[1 << numBits];
        }

        public void Init()
        {
            for (var i = 1; i < _models.Length; i++)
            {
                _models[i].Init();
            }
        }

        public uint Decode(RangeDecoder range)
        {
            uint m = 1;
            for (var i = 0; i < _numBits; i++)
            {
                m = (m << 1) + _models[m].Decode(range);
            }

            return m - (1u << _numBits);
        }

        public uint ReverseDecode(RangeDecoder range)
        {
            uint m = 1;
            uint symbol = 0;
            for (var i = 0; i < _numBits; i++)
            {
                var bit = _models[m].Decode(range);
                m = (m << 1) + bit;
                symbol |= bit << i;
            }

            return symbol;
        }

        public static uint ReverseDecode(BitDecoder[] models, uint startIndex, RangeDecoder range, int numBits)
        {
            uint m = 1;
            uint symbol = 0;
            for (var i = 0; i < numBits; i++)
            {
                var bit = models[startIndex + m].Decode(range);
                m = (m << 1) + bit;
                symbol |= bit << i;
            }

            return symbol;
        }
    }

    private sealed class LenDecoder
    {
        private readonly BitDecoder[] _choice = { new BitDecoder(), new BitDecoder() };
        private readonly BitTreeDecoder[] _low = new BitTreeDecoder[16];
        private readonly BitTreeDecoder[] _mid = new BitTreeDecoder[16];
        private BitTreeDecoder _high = new BitTreeDecoder(8);
        public uint PosMask { get; private set; }

        public LenDecoder()
        {
            for (var i = 0; i < 16; i++)
            {
                _low[i] = new BitTreeDecoder(3);
                _mid[i] = new BitTreeDecoder(3);
            }
        }

        public void Create(int numPosStates)
        {
            PosMask = (uint)numPosStates - 1;
        }

        public void Init()
        {
            _choice[0].Init();
            _choice[1].Init();
            for (var i = 0; i <= PosMask; i++)
            {
                _low[i].Init();
                _mid[i].Init();
            }

            _high.Init();
        }

        public uint Decode(RangeDecoder range, uint posState)
        {
            if (_choice[0].Decode(range) == 0)
            {
                return _low[posState].Decode(range);
            }

            if (_choice[1].Decode(range) == 0)
            {
                return 8 + _mid[posState].Decode(range);
            }

            return 16 + _high.Decode(range);
        }
    }

    private sealed class LiteralDecoder
    {
        private Decoder2[] _coders = Array.Empty<Decoder2>();
        private int _numPrevBits;
        private int _numPosBits;
        private uint _posMask;

        public void Create(int numPosBits, int numPrevBits)
        {
            _numPosBits = numPosBits;
            _numPrevBits = numPrevBits;
            _posMask = (1u << numPosBits) - 1;
            _coders = new Decoder2[1 << (numPrevBits + numPosBits)];
            for (var i = 0; i < _coders.Length; i++)
            {
                _coders[i] = new Decoder2();
                _coders[i].Init();
            }
        }

        public void Init()
        {
            for (var i = 0; i < _coders.Length; i++)
            {
                _coders[i].Init();
            }
        }

        public byte Decode(RangeDecoder range, uint pos, byte prevByte)
        {
            var index = ((pos & _posMask) << _numPrevBits) + (uint)(prevByte >> (8 - _numPrevBits));
            return _coders[index].Decode(range);
        }

        private sealed class Decoder2
        {
            private BitDecoder[] _decoders = Array.Empty<BitDecoder>();

            public void Init()
            {
                _decoders = new BitDecoder[0x300];
                for (var i = 0; i < 0x300; i++)
                {
                    _decoders[i].Init();
                }
            }

            public byte Decode(RangeDecoder range)
            {
                uint symbol = 1;
                do
                {
                    symbol = (symbol << 1) | _decoders[symbol].Decode(range);
                } while (symbol < 0x100);

                return (byte)symbol;
            }
        }
    }

    private sealed class RangeDecoder
    {
        private Stream _stream = Stream.Null;
        public uint Range;
        public uint Code;

        public void Init(Stream stream)
        {
            _stream = stream;
            Range = 0xFFFFFFFF;
            Code = 0;
            stream.ReadByte();
            for (var i = 0; i < 4; i++)
            {
                Code = (Code << 8) | (byte)stream.ReadByte();
            }
        }

        public void Normalize()
        {
            while (Range < 0x1000000)
            {
                Code = (Code << 8) | (byte)_stream.ReadByte();
                Range <<= 8;
            }
        }

        public uint DecodeDirectBits(int numBits)
        {
            uint result = 0;
            for (var i = numBits; i > 0; i--)
            {
                Range >>= 1;
                var t = (Code - Range) >> 31;
                Code -= Range & (t - 1);
                result = (result << 1) | (1 - t);
                if (Range < 0x1000000)
                {
                    Normalize();
                }
            }

            return result;
        }
    }

    private sealed class OutWindow
    {
        private byte[] _buffer = Array.Empty<byte>();
        private uint _pos;
        private uint _windowSize;
        private Stream _stream = Stream.Null;
        private long _limit = -1;
        private long _written;

        public void Create(uint windowSize)
        {
            _windowSize = windowSize;
            _buffer = new byte[windowSize];
        }

        public void Init(Stream stream)
        {
            _stream = stream;
            _pos = 0;
            _written = 0;
        }

        public void SetLimit(long limit)
        {
            _limit = limit;
        }

        public void PutByte(byte b)
        {
            if (_limit >= 0 && _written >= _limit)
            {
                return;
            }

            _buffer[_pos++] = b;
            if (_pos >= _windowSize)
            {
                Flush();
            }

            _written++;
        }

        public byte GetByte(uint distance)
        {
            var pos = _pos - distance - 1;
            if (_pos <= distance)
            {
                pos += _windowSize;
            }

            return _buffer[pos];
        }

        public void CopyBlock(uint distance, uint len)
        {
            for (var i = 0; i < len; i++)
            {
                PutByte(GetByte(distance));
            }
        }

        public void Flush()
        {
            if (_pos == 0)
            {
                return;
            }

            _stream.Write(_buffer, 0, (int)_pos);
            if (_pos >= _windowSize)
            {
                _pos = 0;
            }
        }
    }
}
