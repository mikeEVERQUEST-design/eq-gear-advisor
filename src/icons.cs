using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text.RegularExpressions;

// Reads item pictures from the player's own EverQuest folder. Nothing is copied or changed.
class IconStore {
    string folder; bool vertical = true;
    readonly Dictionary<int, Bitmap> sheets = new Dictionary<int, Bitmap>(), icons = new Dictionary<int, Bitmap>();

    public void SetFolder(string eq) {
        if (folder == eq) return;
        folder = eq;
        icons.Clear(); sheets.Clear(); vertical = true;
        try {
            var xml = Path.Combine(Dir(), "EQUI_Animations.xml");
            if (File.Exists(xml)) {
                var m = Regex.Match(File.ReadAllText(xml), "item\\s*=\\s*\"A_DragItem\".*?<Vertical>\\s*(true|false)", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                if (m.Success) vertical = m.Groups[1].Value.ToLowerInvariant() == "true";
            }
        } catch { }
    }
    string Dir() { return Path.Combine(Path.Combine(folder, "uifiles"), "default"); }

    public bool Found { get { try { return folder != null && (File.Exists(Path.Combine(Dir(), "dragitem1.dds")) || File.Exists(Path.Combine(Dir(), "dragitem1.tga"))); } catch { return false; } } }

    public Bitmap Get(int id) {
        if (folder == null || id < 500) return null;
        Bitmap bmp;
        if (icons.TryGetValue(id, out bmp)) return bmp;
        try {
            int n = id - 500, cell = n % 36;
            var sheet = Sheet(n / 36 + 1);
            if (sheet != null) {
                int a = cell / 6, b = cell % 6, col = vertical ? a : b, row = vertical ? b : a;
                int s = 40 * sheet.Width / 256;
                bmp = sheet.Clone(new Rectangle(col * s, row * s, s, s), PixelFormat.Format32bppArgb);
            }
        } catch { bmp = null; }
        icons[id] = bmp;
        return bmp;
    }

    Bitmap Sheet(int n) {
        Bitmap b;
        if (sheets.TryGetValue(n, out b)) return b;
        try {
            var dds = Path.Combine(Dir(), "dragitem" + n + ".dds"); var tga = Path.Combine(Dir(), "dragitem" + n + ".tga");
            if (File.Exists(dds)) b = Decode(File.ReadAllBytes(dds)); else if (File.Exists(tga)) b = Decode(File.ReadAllBytes(tga));
        } catch { b = null; }
        sheets[n] = b;
        return b;
    }

    static Bitmap Decode(byte[] d) {
        int w, h; byte[] px;
        if (d.Length > 128 && d[0] == 'D' && d[1] == 'D' && d[2] == 'S') px = Dds(d, out w, out h); else px = Tga(d, out w, out h);
        if (px == null) return null;
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < h; y++) System.Runtime.InteropServices.Marshal.Copy(px, y * w * 4, new IntPtr(data.Scan0.ToInt64() + y * data.Stride), w * 4);
        bmp.UnlockBits(data);
        return bmp;
    }

    static int Shift(uint mask) { int s = 0; if (mask == 0) return 0; while ((mask & 1) == 0) { mask >>= 1; s++; } return s; }
    static byte Channel(uint v, uint mask, byte none) {
        if (mask == 0) return none;
        int s = Shift(mask); uint max = mask >> s;
        return (byte)(((v & mask) >> s) * 255 / max);
    }

    static byte[] Dds(byte[] d, out int w, out int h) {
        h = BitConverter.ToInt32(d, 12); w = BitConverter.ToInt32(d, 16);
        if (w <= 0 || h <= 0 || w > 4096 || h > 4096) return null;
        var o = new byte[w * h * 4];
        uint flags = BitConverter.ToUInt32(d, 80);
        if ((flags & 4) == 0) {
            int bytes = BitConverter.ToInt32(d, 88) / 8;
            uint r = BitConverter.ToUInt32(d, 92), g = BitConverter.ToUInt32(d, 96), b = BitConverter.ToUInt32(d, 100), a = (flags & 1) != 0 ? BitConverter.ToUInt32(d, 104) : 0;
            for (int i = 0, p = 128; i < w * h; i++, p += bytes) {
                uint v = 0; for (int k = 0; k < bytes; k++) v |= (uint)d[p + k] << (8 * k);
                o[i * 4] = Channel(v, b, 0); o[i * 4 + 1] = Channel(v, g, 0); o[i * 4 + 2] = Channel(v, r, 0); o[i * 4 + 3] = Channel(v, a, 255);
            }
            return o;
        }
        int kind = d[87] - '0';   // DXT1, DXT3 or DXT5
        if (d[84] != 'D' || d[85] != 'X' || (kind != 1 && kind != 3 && kind != 5)) return null;
        int q = 128;
        var c = new int[4, 4]; var al = new int[8];
        for (int by = 0; by < h; by += 4) for (int bx = 0; bx < w; bx += 4) {
            ulong bits = 0;
            if (kind != 1) {
                bits = BitConverter.ToUInt64(d, q);
                if (kind == 5) {
                    al[0] = d[q]; al[1] = d[q + 1];
                    if (al[0] > al[1]) for (int i = 1; i < 7; i++) al[i + 1] = ((7 - i) * al[0] + i * al[1]) / 7;
                    else { for (int i = 1; i < 5; i++) al[i + 1] = ((5 - i) * al[0] + i * al[1]) / 5; al[6] = 0; al[7] = 255; }
                    bits >>= 16;
                }
                q += 8;
            }
            int c0 = BitConverter.ToUInt16(d, q), c1 = BitConverter.ToUInt16(d, q + 2); uint idx = BitConverter.ToUInt32(d, q + 4); q += 8;
            for (int i = 0; i < 2; i++) {
                int v = i == 0 ? c0 : c1;
                c[i, 2] = ((v >> 11) & 31) * 255 / 31; c[i, 1] = ((v >> 5) & 63) * 255 / 63; c[i, 0] = (v & 31) * 255 / 31; c[i, 3] = 255;
            }
            bool four = kind != 1 || c0 > c1;
            for (int k = 0; k < 3; k++) {
                c[2, k] = four ? (2 * c[0, k] + c[1, k]) / 3 : (c[0, k] + c[1, k]) / 2;
                c[3, k] = four ? (c[0, k] + 2 * c[1, k]) / 3 : 0;
            }
            c[2, 3] = 255; c[3, 3] = four ? 255 : 0;
            for (int i = 0; i < 16; i++) {
                int x = bx + i % 4, y = by + i / 4; if (x >= w || y >= h) continue;
                int e = (int)(idx >> (2 * i)) & 3, t = (y * w + x) * 4;
                o[t] = (byte)c[e, 0]; o[t + 1] = (byte)c[e, 1]; o[t + 2] = (byte)c[e, 2];
                o[t + 3] = kind == 1 ? (byte)c[e, 3] : kind == 3 ? (byte)(((int)(bits >> (4 * i)) & 15) * 17) : (byte)al[(int)(bits >> (3 * i)) & 7];
            }
        }
        return o;
    }

    static byte[] Tga(byte[] d, out int w, out int h) {
        w = BitConverter.ToUInt16(d, 12); h = BitConverter.ToUInt16(d, 14);
        int type = d[2], bytes = d[16] / 8;
        if ((type != 2 && type != 10) || bytes < 3 || w == 0 || h == 0) return null;
        bool top = (d[17] & 32) != 0;
        var o = new byte[w * h * 4];
        int p = 18 + d[0], i = 0;
        while (i < w * h) {
            int run = 1; bool rle = false;
            if (type == 10) { rle = (d[p] & 128) != 0; run = (d[p] & 127) + 1; p++; }
            for (int k = 0; k < run && i < w * h; k++, i++) {
                int y = top ? i / w : h - 1 - i / w, t = (y * w + i % w) * 4;
                o[t] = d[p]; o[t + 1] = d[p + 1]; o[t + 2] = d[p + 2]; o[t + 3] = bytes == 4 ? d[p + 3] : (byte)255;
                if (!rle || k == run - 1) p += bytes;
            }
        }
        return o;
    }
}

class StatBar { public string Name; public double Now, Free, All; }

