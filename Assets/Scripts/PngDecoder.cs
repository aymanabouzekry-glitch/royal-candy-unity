// Royal Candy — pure-C# PNG decoder (no Unity image APIs).
// Unity 6 in this project has no usable built-in byte-array-to-texture
// loader in the referenced assemblies (that was the CS1069), so PNGs are
// decoded here by hand. Handles exactly the PNGs we ship:
// 8-bit, non-interlaced, colour type 6 (RGBA) or 2 (RGB), filter types 0-4.
// PNG rows are top-to-bottom; Unity textures are bottom-up, so rows are
// flipped while converting to Color32[].
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

namespace RoyalCandy
{
    public static class PngDecoder
    {
        private static readonly byte[] Signature =
            { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        // Returns null on any failure. width/height are 0 on failure.
        public static Color32[] Decode(byte[] png, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (png == null || png.Length < 8) return null;
            for (int i = 0; i < 8; i++)
                if (png[i] != Signature[i]) return null;

            int pos = 8;
            int channels = 0;
            byte[] idat = null;
            var idatParts = new List<byte[]>();
            bool sawIhdr = false;

            while (pos + 8 <= png.Length)
            {
                int length = ReadInt32BE(png, pos);
                if (length < 0 || pos + 12 + length > png.Length) return null;
                string type = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
                int dataStart = pos + 8;

                if (type == "IHDR")
                {
                    if (length != 13 || sawIhdr) return null;
                    sawIhdr = true;
                    width = ReadInt32BE(png, dataStart);
                    height = ReadInt32BE(png, dataStart + 4);
                    int bitDepth = png[dataStart + 8];
                    int colourType = png[dataStart + 9];
                    int compression = png[dataStart + 10];
                    int filterMethod = png[dataStart + 11];
                    int interlace = png[dataStart + 12];
                    if (width <= 0 || height <= 0) return null;
                    if (bitDepth != 8) return null;
                    if (compression != 0 || filterMethod != 0) return null;
                    if (interlace != 0) return null;
                    if (colourType == 6) channels = 4;
                    else if (colourType == 2) channels = 3;
                    else return null;
                }
                else if (type == "IDAT")
                {
                    var part = new byte[length];
                    Buffer.BlockCopy(png, dataStart, part, 0, length);
                    idatParts.Add(part);
                }
                else if (type == "IEND")
                {
                    break;
                }

                pos += 12 + length;
            }

            if (!sawIhdr || idatParts.Count == 0) return null;
            int totalIdat = 0;
            foreach (var part in idatParts) totalIdat += part.Length;
            idat = new byte[totalIdat];
            int off = 0;
            foreach (var part in idatParts)
            {
                Buffer.BlockCopy(part, 0, idat, off, part.Length);
                off += part.Length;
            }

            byte[] raw = Inflate(idat);
            if (raw == null) return null;
            int stride = width * channels;
            int expected = height * (stride + 1);
            if (raw.Length < expected) return null;

            var pixels = new Color32[width * height];
            byte[] prevRow = new byte[stride];
            byte[] curRow = new byte[stride];

            for (int y = 0; y < height; y++)
            {
                int filter = raw[y * (stride + 1)];
                Buffer.BlockCopy(raw, y * (stride + 1) + 1, curRow, 0, stride);
                Unfilter(filter, curRow, prevRow, channels);

                // PNG row y is the top row; Unity row 0 is the bottom row.
                int destRow = height - 1 - y;
                for (int x = 0; x < width; x++)
                {
                    int src = x * channels;
                    byte r = curRow[src];
                    byte g = curRow[src + 1];
                    byte b = curRow[src + 2];
                    byte a = channels == 4 ? curRow[src + 3] : (byte)255;
                    pixels[destRow * width + x] = new Color32(r, g, b, a);
                }

                byte[] tmp = prevRow;
                prevRow = curRow;
                curRow = tmp;
            }

            return pixels;
        }

        private static byte[] Inflate(byte[] zlibData)
        {
            // zlib stream: 2-byte header, raw deflate payload, 4-byte Adler32.
            // DeflateStream reads raw deflate, so skip the header and let it
            // stop at the end of the deflate stream.
            if (zlibData == null || zlibData.Length < 2) return null;
            try
            {
                using (var input = new MemoryStream(zlibData, 2, zlibData.Length - 2))
                using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
                using (var output = new MemoryStream())
                {
                    deflate.CopyTo(output);
                    return output.ToArray();
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Unfilter(int filter, byte[] row, byte[] prev, int bpp)
        {
            switch (filter)
            {
                case 0:
                    break;
                case 1: // Sub
                    for (int i = bpp; i < row.Length; i++)
                        row[i] = (byte)(row[i] + row[i - bpp]);
                    break;
                case 2: // Up
                    for (int i = 0; i < row.Length; i++)
                        row[i] = (byte)(row[i] + prev[i]);
                    break;
                case 3: // Average
                    for (int i = 0; i < row.Length; i++)
                    {
                        int left = i >= bpp ? row[i - bpp] : 0;
                        int avg = (left + prev[i]) >> 1;
                        row[i] = (byte)(row[i] + avg);
                    }
                    break;
                case 4: // Paeth
                    for (int i = 0; i < row.Length; i++)
                    {
                        int a = i >= bpp ? row[i - bpp] : 0;
                        int b = prev[i];
                        int c = i >= bpp ? prev[i - bpp] : 0;
                        row[i] = (byte)(row[i] + Paeth(a, b, c));
                    }
                    break;
                default:
                    throw new InvalidDataException("Unknown PNG filter " + filter);
            }
        }

        private static int Paeth(int a, int b, int c)
        {
            int p = a + b - c;
            int pa = Math.Abs(p - a);
            int pb = Math.Abs(p - b);
            int pc = Math.Abs(p - c);
            if (pa <= pb && pa <= pc) return a;
            if (pb <= pc) return b;
            return c;
        }

        private static int ReadInt32BE(byte[] data, int offset)
        {
            return (data[offset] << 24) | (data[offset + 1] << 16) |
                   (data[offset + 2] << 8) | data[offset + 3];
        }
    }
}
