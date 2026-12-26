using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Built-in vector portrait. User skins override each pose independently.
static class Mascot
{
    static Brush Color(string hex)
    {
        return Talk.Paint(hex);
    }
    static Pen Outline(string color, double width)
    {
        return new Pen(Color(color), width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round,
                                              LineJoin = PenLineJoin.Round };
    }
    static void Ink(DrawingContext g, string path, string fill = null, string stroke = "#5A344E",
                    double width = 3.5)
    {
        g.DrawGeometry(fill == null ? null : Color(fill), stroke == null ? null : Outline(stroke, width),
                       Geometry.Parse(path));
    }
    static BitmapSource ClearBorder(BitmapSource image)
    {
        var src = new FormatConvertedBitmap(image, PixelFormats.Bgra32, null, 0);
        int w = src.PixelWidth, h = src.PixelHeight;
        var pixels = new byte[w * h * 4];
        src.CopyPixels(pixels, w * 4, 0);
        var queue = new System.Collections.Generic.Queue<int>();
        Action<int> add = i =>
        {
            int k = i * 4;
            if (pixels[k + 3] != 0 && Math.Min(pixels[k], Math.Min(pixels[k + 1], pixels[k + 2])) >= 244)
            {
                pixels[k + 3] = 0;
                queue.Enqueue(i);
            }
        };
        for (int i = 0; i < w * h; ++i)
            if (i < w || i >= w * (h - 1) || i % w == 0 || i % w == w - 1) add(i);
        while (queue.Count != 0)
        {
            int i = queue.Dequeue();
            if (i >= w) add(i - w);
            if (i < w * (h - 1)) add(i + w);
            if (i % w > 0) add(i - 1);
            if (i % w < w - 1) add(i + 1);
        }
        return BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, pixels, w * 4);
    }
    internal static BitmapSource Load(int pose)
    {
        string root = AppDomain.CurrentDomain.BaseDirectory;
        var name = new[] { "idle.png", "kiss.png", "cheer.png" }[pose];
        var legacy = new[] { "Bouquet.png", "2.jpg", "1.jpg" }[pose];
        foreach (var file in new[] { Path.Combine(root, "Skins", name), Path.Combine(root, "Skins", legacy),
                                     Path.Combine(root, legacy) })
        {
            if (!File.Exists(file)) continue;
            try
            {
                using (var stream = File.OpenRead(file))
                {
                    var b = new BitmapImage();
                    b.BeginInit();
                    b.CacheOption = BitmapCacheOption.OnLoad;
                    b.StreamSource = stream;
                    b.DecodePixelWidth = 768;
                    b.EndInit();
                    if (b.PixelHeight > 2048) continue;
                    var result = file.EndsWith(".jpg") ? ClearBorder(b) : b;
                    result.Freeze();
                    return result;
                }
            }
            catch (Exception) { } // An invalid optional skin must not prevent startup.
        }
        return Draw(pose);
    }
    const string Hair = "#FFA9C9", Shade = "#E97FA7", Line = "#633450", Skin = "#FFF1E8";
    static void Dot(DrawingContext g, double x, double y, double w, double h, string color)
    {
        g.DrawEllipse(Color(color), null, new Point(x, y), w, h);
    }
    static void Flower(DrawingContext g, double x, double y, double scale, string fill)
    {
        g.PushTransform(new TranslateTransform(x, y));
        g.PushTransform(new ScaleTransform(scale, scale));
        Ink(g, "M-5 -6 C-5 -17 6 -17 6 -6 C17 -10 19 2 9 4 C15 15 3 17 0 9 C-7 19 -16 10 -9 4 C-21 1 -14 -10 -5 -6Z",
            fill, Line, 2.4);
        Dot(g, 0, 0, 5, 5, "#DF8858");
        Dot(g, -1, -1, 4, 4, "#FFE277");
        g.Pop();
        g.Pop();
    }
    static BitmapSource Draw(int pose)
    {
        var v = new DrawingVisual();
        using (var g = v.RenderOpen())
        {
            g.PushTransform(new ScaleTransform(3, 3));
            // Hair, ribbon and little cape.
            Ink(g, "M41 103 Q68 36 128 48 Q209 36 208 127 Q206 172 234 180 Q230 198 208 193 Q221 213 193 224 Q171 236 146 211 L94 212 C73 246 21 222 30 192 Q14 194 9 177 Q38 182 41 103Z", Shade);
            Ink(g, "M45 132 Q49 199 16 204 Q54 219 69 188 Q79 210 54 222 Q93 230 92 176 L75 130", Hair);
            Ink(g, "M43 103 Q4 81 14 121 Q10 147 44 127 L25 155 L47 149 L52 120", "#9D639E");
            Ink(g, "M76 222 Q85 169 124 162 Q168 165 177 223 Q132 241 76 222Z", "#FFFAF8");
            Ink(g, "M87 183 L123 218 L160 182 L148 168 H99 Z", "#95639E");
            Ink(g, "M124 185 L134 199 L124 213 L114 199Z", "#96E1EA", Line, 2);
            if (pose == 2)
                Ink(g, "M92 194 C65 219 29 179 26 152 Q5 143 12 131 Q14 124 22 130 Q24 113 33 124 Q39 123 39 141 L83 168 M158 194 C185 219 221 179 222 152 Q243 143 236 131 Q234 124 226 130 Q224 113 215 124 Q209 123 209 141 L165 168", Skin);
            // Face and ears.
            Ink(g, "M49 117 C54 73 80 55 130 55 Q203 54 202 129 Q197 182 125 182 Q54 181 49 117Z", Skin);
            Ink(g, "M61 130 Q30 125 23 106 Q48 109 59 115 M190 132 Q225 128 233 100 Q207 107 195 113", Skin);
            Ink(g, "M50 121 L41 116 M203 119 L216 112", null, "#E89798", 2.5);
            foreach (int x in new[] { 91, 161 })
            {
                int side = x < 125 ? -1 : 1;
                Dot(g, x + 11 * side, 147, 14, 7, "#FFB3B7");
                if (pose == 0)
                {
                    Dot(g, x, 125, 13, 19, "#502F58");
                    Dot(g, x, 128, 10, 14, "#7856AB");
                    Dot(g, x, 133, 9, 8, "#65B3DE");
                    Dot(g, x, 122, 6, 10, "#46336C");
                    Dot(g, x - 5, 117, 5, 5, "#FFFFFF");
                    Dot(g, x + 4, 133, 3, 3, "#FFF5FB");
                }
            }
            if (pose == 0)
            {
                Ink(g, "M70 106 Q73 114 81 111 Q94 102 104 116 M148 116 Q158 101 173 111 Q180 114 183 105", null, Line, 4);
                Ink(g, "M117 151 Q126 161 135 151", null, Line, 3);
            }
            else if (pose == 1)
            {
                Ink(g, "M74 123 Q89 137 104 124 M147 124 Q163 137 178 123", null, Line, 5);
                Ink(g, "M121 145 Q138 146 124 152 Q138 158 120 159", null, Line, 3);
            }
            else
            {
                Ink(g, "M75 130 Q90 106 105 130 M147 130 Q162 106 177 130", null, Line, 5);
                Ink(g, "M109 145 Q125 149 142 145 Q139 171 126 170 Q112 170 109 145Z", "#F46F90", Line, 3);
            }
            // Fringe, side curls and beret.
            Ink(g, "M48 92 Q59 37 127 43 Q192 38 207 95 C215 127 190 148 210 162 Q177 166 185 119 Q191 103 168 84 Q171 101 179 102 Q153 104 130 73 Q129 93 108 102 L111 82 Q95 102 70 103 C60 140 87 151 53 173 Q64 152 47 141 Q30 128 48 92Z", Hair);
            Ink(g, "M63 94 Q78 96 96 78 M122 73 L119 84 M146 78 Q158 92 165 92 M195 116 Q202 99 188 87", null, "#FFDDEB", 5);
            Ink(g, "M100 25 Q88 5 103 5 Q114 6 116 22", "#FFF9F0");
            Ink(g, "M41 87 C7 75 39 32 91 20 C148 3 208 17 214 53 Q218 67 194 72 Q128 39 41 87Z", "#FFFCF8");
            Ink(g, "M41 81 Q135 30 202 65 L199 80 Q133 45 44 96Z", "#FFDFEA");
            Ink(g, "M56 54 Q77 35 105 32", null, "#F9DFE3", 5);
            Ink(g, "M182 63 Q179 29 203 34 L201 57 Q231 44 225 70 L196 75Z", "#88588F");
            Flower(g, 193, 69, 1.08, "#FFF0F5");
            Flower(g, 174, 59, .65, "#FF81A5");
            if (pose == 0)
            {
                Ink(g, "M132 224 L135 179 L187 183 L158 237 Z", "#FCDCAA");
                Ink(g, "M144 183 Q116 184 115 156 Q137 158 144 183 M176 190 Q196 154 221 167 Q205 197 176 190Z", "#8BCBA2");
                Flower(g, 149, 169, 1.05, "#FF7897");
                Flower(g, 177, 172, 1.2, "#FFFDF0");
                Flower(g, 192, 191, .9, "#F68DB8");
                Flower(g, 158, 193, 1.08, "#FFC2D2");
                Flower(g, 129, 187, .8, "#FFF7EE");
                Ink(g, "M95 201 C102 181 134 197 131 209 Q122 227 99 214Z M184 202 Q201 204 188 216 Q168 230 164 214 Q162 206 184 202Z", Skin);
                Ink(g, "M144 214 Q121 204 131 228 L145 218 Q164 233 161 210Z", "#CA527E", Line, 2);
            }
            else if (pose == 1)
            {
                Ink(g, "M80 208 Q63 186 106 160 Q125 153 120 170 Q137 165 129 180 L102 212Z", Skin);
                Ink(g, "M205 112 C166 87 192 65 205 84 C222 61 246 89 205 112Z", "#FF6392", Line, 3);
            }
            else
                Ink(g, "M21 54 L26 70 L38 75 L26 79 L21 95 L16 79 L5 75 L16 70Z M223 10 L227 24 L240 28 L227 32 L223 46 L219 32 L207 28 L219 24Z", "#FFDB78", "#B66840", 2);
            g.Pop();
        }
        var bitmap = new RenderTargetBitmap(744, 744, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(v);
        bitmap.Freeze();
        return bitmap;
    }
}
