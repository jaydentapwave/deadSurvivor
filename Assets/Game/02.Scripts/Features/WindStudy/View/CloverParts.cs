using System;
using System.Collections.Generic;
using UnityEngine;

namespace WindStudy
{
    // Each polygon uses source pixels from the top left of a 396 x 724 strip.
    public sealed class CloverParts
    {
        private const int Strip = 396;
        private const int Margin = 18;
        public const int Width = Strip + 2 * Margin;
        public const int Height = 724;
        private const string Root = "Art/Clover/";
        private static readonly int[,] Ankles = { {132,252}, {136,246}, {149,251}, {134,245} };
        private static readonly int[,] Boots = { {132,252}, {136,246}, {149,251}, {137,250} };

        [Serializable]
        private sealed class Pattern
        {
            public string name = "";
            public string sheet = "";
            public int x = 0;
            public int[] points = null;
        }

        [Serializable]
        private sealed class Catalog
        {
            public Pattern[] parts = null;
        }

        private readonly struct Span
        {
            public readonly int Start;
            public readonly Color32[] Pixels;
            public Span(int start, Color32[] pixels)
            {
                Start = start;
                Pixels = pixels;
            }
        }

        private readonly List<Span>[] _pieces = new List<Span>[19];
        private readonly Color32[] _buffer = new Color32[Width * Height];
        private readonly Color32[] _eyes;
        private readonly Color32[] _overlap;
        private readonly CloverIdle _idle = CloverIdle.Load();
        private readonly int[] _lastCel = { -1, -1, -1, -1 };
        private readonly Pattern[] _patterns = JsonUtility.FromJson<Catalog>(Resources.Load<TextAsset>(Root + "patterns").text).parts;

        public static Texture2D Sheet(string id, bool readable)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = id, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            if (!texture.LoadImage(Resources.Load<TextAsset>(Root + id).bytes, !readable))
            {
                throw new InvalidOperationException(id);
            }
            return texture;
        }

        private static Color32[] ReadAtlas(string id, out int width)
        {
            var texture = Sheet(id, true);
            width = texture.width;
            var pixels = texture.GetPixels32();
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(texture);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
            return pixels;
        }

        public CloverParts()
        {
            _eyes = ReadAtlas("eyelids", out _);
            _overlap = ReadAtlas("overlap", out _);
            foreach (string id in new[] { "mix", "town", "roam" })
            {
                var pixels = ReadAtlas(id, out int width);
                for (int i = 0; i < _patterns.Length; i++)
                {
                    var pattern = _patterns[i];
                    if (pattern.sheet == id)
                    {
                        // Hair tips occasionally extend past the old, tightly cropped strip.
                        if (i < 4)
                        {
                            for (int j = 0; j < pattern.points.Length; j += 2)
                            {
                                if (pattern.points[j] == 0 || pattern.points[j] == Strip)
                                {
                                    pattern.points[j] += pattern.points[j] == 0 ? -Margin : Margin;
                                }
                            }
                        }
                        _pieces[i] = Slice(pattern, pixels, width);
                    }
                }
            }
        }

        public string Label(int slot, int variant) => _patterns[slot * 4 + variant].name;

        // Convert the authored contours into horizontal runs once. Transparent source
        // pixels stay out of the runs so the clothing underneath remains visible.
        private static List<Span> Slice(Pattern pattern, Color32[] pixels, int stride)
        {
            var result = new List<Span>();
            int[] path = pattern.points;
            var cuts = new List<int>();
            for (int y = 0; y < Height; y++)
            {
                cuts.Clear();
                for (int i = 0, j = path.Length - 2; i < path.Length; j = i, i += 2)
                {
                    int a = path[j + 1], b = path[i + 1];
                    if ((y >= a) != (y >= b))
                    {
                        cuts.Add(Mathf.RoundToInt(path[j] + (y + .5f - a) * (path[i] - path[j]) / (b - a)));
                    }
                }
                cuts.Sort();
                int row = Height - 1 - y;
                int source = row * stride + pattern.x;
                for (int i = 0; i < cuts.Count; i += 2)
                {
                    int start = cuts[i], end = cuts[i + 1];
                    while (start < end)
                    {
                        if (pixels[source + start].a < 80)
                        {
                            start++;
                            continue;
                        }
                        int x = start + 1;
                        while (x < end && x != 196 && pixels[source + x].a >= 80)
                        {
                            x++;
                        }
                        var run = new Color32[x - start];
                        Array.Copy(pixels, source + start, run, 0, run.Length);
                        result.Add(new Span(row * Width + start + Margin, run));
                        start = x;
                    }
                }
            }
            return result;
        }

        private void Layer(int piece, int dx = 0, int dy = 0, int right = 0)
        {
            foreach (var run in _pieces[piece])
            {
                int shift = piece >= 12 && piece < 16 && run.Start % Width >= 196 + Margin ? right : dx;
                Array.Copy(run.Pixels, 0, _buffer, run.Start + shift - dy * Width, run.Pixels.Length);
            }
        }

        // Place the visible back of the bag first. The sleeve covers its inner seam.
        private void Backpack(int top, Vector2Int offset)
        {
            foreach (var run in _pieces[top])
            {
                int x = run.Start % Width - Margin;
                int y = Height - 1 - run.Start / Width;
                if (x < 101 && y >= 370 && y < 509)
                {
                    Array.Copy(run.Pixels, 0, _buffer, run.Start + offset.x - offset.y * Width,
                        Math.Min(101 - x, run.Pixels.Length));
                }
            }
        }

        private void Patch(Color32[] atlas, int stride, int sx, int sy, int w, int h, int x, int y)
        {
            for (int row = 0; row < h; row++)
            {
                int source = atlas.Length - (sy + row + 1) * stride + sx;
                int target = (Height - 1 - y - row) * Width + Margin + x;
                for (int col = 0; col < w; col++)
                {
                    var pixel = atlas[source + col];
                    if (pixel.a >= 128)
                    {
                        pixel.a = 255;
                        _buffer[target + col] = pixel;
                    }
                }
            }
        }

        public void Render(CloverWardrobe wardrobe, int hero, Texture2D output, int tick = 0, bool force = true)
        {
            int cel = _idle.Cel(hero, tick);
            if (!force && _lastCel[hero] == cel)
            {
                return;
            }
            _lastCel[hero] = cel;
            var body = _idle.Offset(cel, 0);
            var head = _idle.Offset(cel, 1);
            int hair = wardrobe.Get(hero, 0), top = 4 + wardrobe.Get(hero, 1);
            int lower = wardrobe.Get(hero, 2), boots = wardrobe.Get(hero, 3);
            Array.Clear(_buffer, 0, _buffer.Length);
            Patch(_overlap, Strip, 0, lower * 181, Strip, 181, 0, 423);
            Layer(16, Ankles[lower, 0] - 136);
            Layer(17, Ankles[lower, 1] - 250);
            if (lower == 0)
            {
                Layer(18, 0, -48);
            }
            Layer(8 + lower);
            Layer(12 + boots, Ankles[lower, 0] - Boots[boots, 0], 0, Ankles[lower, 1] - Boots[boots, 1]);
            Backpack(top, _idle.Offset(cel, 2));
            for (int y = 323; y < 347; y++)
            {
                Array.Fill(_buffer, new Color32(100, 53, 39, 255),
                    (Height - 1 - y - body.y) * Width + Margin + 183 + body.x, 57);
            }
            Layer(top, body.x, body.y);
            Layer(hair, head.x, head.y);
            int lid = cel & 3;
            if (lid != 0)
            {
                Patch(_eyes, 376, (lid - 1) * 188, hair * 90, 188, 90, 140 + head.x, 210 + head.y);
            }
            output.SetPixels32(_buffer);
            output.Apply(false);
        }
    }
}
