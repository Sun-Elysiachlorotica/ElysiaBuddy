using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Original post bunny, drawn at any DPI. Optional transparent local skins override individual poses.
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
    internal static BitmapSource Load(int pose)
    {
        var file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Skins",
                                new[] { "idle.png", "kiss.png", "cheer.png" }[pose]);
        if (File.Exists(file))
        {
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
                    b.Freeze();
                    return b;
                }
            }
            catch (Exception)
            {
            }
        }
        var v = new DrawingVisual();
        using (var g = v.RenderOpen())
        {
            g.PushTransform(new ScaleTransform(3, 3));
            const string cream = "#FFFCF2", pink = "#FFA1BD", dark = "#5A344E";
            Ink(g,
                "M81 88 C52 65 37 20 57 14 C80 5 104 53 110 79 M139 74 C151 15 179 1 190 21 C201 44 179 78 " +
                "168 92",
                cream);
            Ink(g, "M88 74 Q43 20 63 22 Q77 24 101 71 M149 72 Q173 4 183 26 Q189 41 162 79", "#FFC4D2", null);
            Ink(g,
                "M79 146 Q48 171 69 207 C52 226 86 235 106 220 L142 220 C158 236 197 226 179 207 Q199 168 " +
                "168 142 Z",
                cream);
            Ink(g, "M66 209 Q85 201 98 219 M151 219 Q162 202 180 210", null, dark, 2.5);
            if (pose == 2)
                Ink(g, "M70 170 C33 123 11 161 57 191 M173 172 C217 119 238 158 186 190", cream);
            Ink(g,
                "M45 117 C45 74 79 54 121 54 C170 53 204 78 203 117 C207 152 178 173 124 173 C64 173 41 153 " +
                "45 117Z",
                cream);
            Ink(g, "M47 124 C51 166 184 191 201 122 C204 155 172 171 124 171 C76 171 47 155 47 124Z", "#FBE9DE",
                null);
            Ink(g, "M48 82 C17 54 68 27 101 29 Q143 26 146 59 Q103 79 48 82 Z", "#DC517C");
            Ink(g, "M46 68 Q90 64 140 48 L147 66 Q97 83 48 86 Z", "#93365C");
            Ink(g, "M56 83 Q96 58 149 62 C162 79 100 89 56 83Z", "#FC91A9");
            Ink(g, "M79 47 L87 51 L93 43 L94 52 L104 55 L95 60 L95 68 L87 62 L79 67 L81 58 L73 54 L81 52 Z",
                "#FFE182", "#93365C", 2);
            foreach (int x in new[] { 86, 162 })
            {
                g.DrawEllipse(Color("#FFB2BB"), null, new Point(x + (x < 120 ? -12 : 12), 136), 13, 7);
                if (pose == 0)
                {
                    g.DrawEllipse(Color(dark), null, new Point(x, 118), 8, 11);
                    g.DrawEllipse(Brushes.White, null, new Point(x - 2, 114), 3, 3);
                }
            }
            if (pose != 0)
                Ink(g,
                    pose == 1 ? "M76 115 Q87 125 97 115 M151 115 Q161 125 172 115"
                              : "M76 121 Q86 102 97 121 M151 121 Q162 102 172 121",
                    null, dark, 5);
            if (pose == 0)
                Ink(g, "M113 131 Q118 141 124 132 Q131 141 136 131", null, dark, 3);
            else if (pose == 1)
                Ink(g, "M119 128 Q137 130 123 135 Q134 140 117 141", null, dark, 3);
            else
                Ink(g, "M111 129 Q124 133 137 129 Q135 148 124 148 Q113 148 111 129Z", "#FA7991", dark, 3);
            g.PushTransform(new RotateTransform(-7, 123, 187));
            Ink(g,
                "M82 166 H161 Q167 166 167 173 V205 Q167 211 161 211 H84 Q78 211 78 205 V172 Q78 166 82 166 Z",
                "#FFB9CD");
            Ink(g, "M80 207 L108 183 M164 207 L136 183", null, "#CE6387", 2);
            Ink(g, "M80 169 L117 193 Q123 197 129 193 L165 169", "#FFF1ED", dark, 3);
            Ink(g, "M123 201 C94 182 117 174 123 185 C132 172 151 185 123 201Z", "#EB537F", dark, 2);
            g.Pop();
            if (pose != 2)
                Ink(g,
                    "M66 176 C87 158 107 183 85 194 Q70 201 62 188 M180 176 C161 158 140 183 161 194 Q179 " +
                    "200 185 188",
                    cream);
            if (pose == 1)
                Ink(g, "M205 106 C170 85 190 64 205 79 C220 60 241 84 205 106Z", pink, "#B94374", 3);
            if (pose == 2)
                Ink(g,
                    "M22 91 L26 108 L39 112 L26 116 L22 130 L17 116 L6 112 L17 108 Z M221 60 L226 78 L240 82 " +
                    "L226 87 L221 102 L216 87 L203 82 L216 78 Z",
                    "#FFDB78", "#B66840", 2);
            g.Pop();
        }
        var result = new RenderTargetBitmap(744, 744, 96, 96, PixelFormats.Pbgra32);
        result.Render(v);
        result.Freeze();
        return result;
    }
}
