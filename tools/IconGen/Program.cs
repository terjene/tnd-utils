// Generer:  dotnet run --project tools/IconGen -- src/TndUtils/Icons docs/icons.png
// Sjekk:    dotnet run --project tools/IconGen -- --verify src/TndUtils/Icons
using System.Buffers.Binary;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace IconGen;

/// <summary>
/// Byggverktøy som tegner tray-ikonene til TND Utils med vektor-primitiver,
/// skriver én .ico per tilstand og tema, og lager en forhåndsvisning i PNG.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--verify")
        {
            return IcoVerifier.Verify(args[1]) ? 0 : 1;
        }

        if (args.Length != 2)
        {
            Console.Error.WriteLine("Bruk: IconGen <utmappe> <png-forhåndsvisning>");
            Console.Error.WriteLine("      IconGen --verify <mappe>");
            return 2;
        }

        string outDir = args[0];
        string previewPath = args[1];
        Directory.CreateDirectory(outDir);

        foreach (IconState state in IconSpec.States)
        {
            foreach (IconTheme theme in IconSpec.Themes)
            {
                List<byte[]> pngs = [];
                foreach (int size in IconSpec.Sizes)
                {
                    using Bitmap bitmap = IconPainter.Render(state, size, IconSpec.Ink(theme));
                    pngs.Add(PngBytes(bitmap));
                }

                string path = Path.Combine(outDir, IconSpec.FileName(state, theme));
                IcoWriter.Write(path, IconSpec.Sizes, pngs);
                Console.WriteLine($"Skrev {path}");
            }
        }

        string? previewDir = Path.GetDirectoryName(Path.GetFullPath(previewPath));
        if (previewDir is not null)
        {
            Directory.CreateDirectory(previewDir);
        }

        using (Bitmap preview = PreviewSheet.Render())
        {
            preview.Save(previewPath, ImageFormat.Png);
        }

        Console.WriteLine($"Skrev {previewPath}");
        return IcoVerifier.Verify(outDir) ? 0 : 1;
    }

    /// <summary>Koder et bilde som PNG.</summary>
    internal static byte[] PngBytes(Bitmap bitmap)
    {
        using MemoryStream stream = new();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}

/// <summary>Tilstandene ikonene tegnes for. Speiler <c>TndUtils.Tray.TrayIconState</c>.</summary>
internal enum IconState
{
    Sleep,
    Awake,
    Locked,
    Unknown,
}

/// <summary>Temaet ikonet er laget for, oppkalt etter oppgavelinjen.</summary>
internal enum IconTheme
{
    /// <summary>Lys oppgavelinje, mørk tegning.</summary>
    Light,

    /// <summary>Mørk oppgavelinje, lys tegning.</summary>
    Dark,
}

/// <summary>Faste verdier: størrelser, farger og filnavn.</summary>
internal static class IconSpec
{
    public static readonly int[] Sizes = [16, 20, 24, 32, 40, 48];

    public static readonly IconState[] States = [IconState.Sleep, IconState.Awake, IconState.Locked, IconState.Unknown];

    public static readonly IconTheme[] Themes = [IconTheme.Light, IconTheme.Dark];

    public static Color Ink(IconTheme theme) =>
        theme == IconTheme.Light ? Color.FromArgb(0x1F, 0x1F, 0x1F) : Color.FromArgb(0xF3, 0xF3, 0xF3);

    public static Color Taskbar(IconTheme theme) =>
        theme == IconTheme.Light ? Color.FromArgb(0xF3, 0xF3, 0xF3) : Color.FromArgb(0x20, 0x20, 0x20);

    public static string FileName(IconState state, IconTheme theme) =>
        $"{state.ToString().ToLowerInvariant()}-{theme.ToString().ToLowerInvariant()}.ico";
}

/// <summary>
/// Dekning per piksel (0–1) for én størrelse. Formene tegnes hver for seg som masker,
/// legges sammen eller trekkes fra, og fargelegges til slutt i én farge.
/// </summary>
internal sealed class Mask
{
    private readonly float[] _alpha;

    public Mask(int size)
    {
        Size = size;
        _alpha = new float[size * size];
    }

    public int Size { get; }

    /// <summary>Antall delprøver per akse. Kantutjevningen gjøres selv ved supersampling.</summary>
    private const int Samples = 8;

    /// <summary>
    /// Tegner med hvit pensel på gjennomsiktig bunn i <see cref="Samples"/> ganger størrelsen,
    /// uten GDI+-kantutjevning, og tar snittet per piksel. Det gir symmetrisk og eksakt
    /// dekning, der GDI+ sin egen kantutjevning skjever avrundede hjørner med en halv piksel.
    /// </summary>
    public static Mask Draw(int size, Action<Graphics> draw)
    {
        int big = size * Samples;
        using Bitmap bitmap = new(big, big, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bitmap))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.ScaleTransform(Samples, Samples);
            draw(g);
        }

        BitmapData data = bitmap.LockBits(new Rectangle(0, 0, big, big), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] bytes = new byte[data.Stride * big];
        int stride = data.Stride;
        Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
        bitmap.UnlockBits(data);

        Mask mask = new(size);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int sum = 0;
                for (int sy = 0; sy < Samples; sy++)
                {
                    int row = ((y * Samples) + sy) * stride;
                    for (int sx = 0; sx < Samples; sx++)
                    {
                        sum += bytes[row + (((x * Samples) + sx) * 4) + 3];
                    }
                }

                mask._alpha[(y * size) + x] = sum / (255f * Samples * Samples);
            }
        }

        return mask;
    }

    /// <summary>Legger til en annen maske (union).</summary>
    public Mask Add(Mask other)
    {
        for (int i = 0; i < _alpha.Length; i++)
        {
            _alpha[i] = Math.Max(_alpha[i], other._alpha[i]);
        }

        return this;
    }

    /// <summary>Trekker en annen maske fra (hull).</summary>
    public Mask Subtract(Mask other)
    {
        for (int i = 0; i < _alpha.Length; i++)
        {
            _alpha[i] *= 1f - other._alpha[i];
        }

        return this;
    }

    /// <summary>Lager et bilde i én farge med masken som alfa.</summary>
    public Bitmap ToBitmap(Color ink)
    {
        Bitmap bitmap = new(Size, Size, PixelFormat.Format32bppArgb);
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                int a = (int)MathF.Round(Math.Clamp(_alpha[(y * Size) + x], 0f, 1f) * 255f);
                bitmap.SetPixel(x, y, Color.FromArgb(a, ink));
            }
        }

        return bitmap;
    }
}

/// <summary>
/// Tegner ikonene. Alle mål er gitt i et rutenett på 16 enheter og skaleres til
/// målstørrelsen, med kanter rundet til hele piksler så strekene blir skarpe.
/// </summary>
internal sealed class IconPainter
{
    private readonly int _s;
    private readonly float _u;

    private IconPainter(int size)
    {
        _s = size;
        _u = size / 16f;
        T = Math.Max(1, E(1f));
    }

    /// <summary>Strektykkelse i piksler.</summary>
    private int T { get; }

    private bool Small => _s < 24;

    public static Bitmap Render(IconState state, int size, Color ink)
    {
        IconPainter p = new(size);
        Mask mask = state switch
        {
            IconState.Sleep => p.Sleep(),
            IconState.Awake => p.OpenLaptop(),
            IconState.Locked => p.WithBadge(p.PadlockCut(), p.Padlock()),
            IconState.Unknown => p.WithBadge(p.QuestionCut(), p.Question()),
            _ => throw new ArgumentOutOfRangeException(nameof(state)),
        };
        return mask.ToBitmap(ink);
    }

    /// <summary>Enhet i rutenettet til hel piksel.</summary>
    private int E(float v) => (int)MathF.Round(v * _u, MidpointRounding.AwayFromZero);

    /// <summary>Senterlinje for en strek, lagt så streken dekker hele piksler.</summary>
    private float L(float v) => T % 2 == 1 ? MathF.Floor(v * _u) + 0.5f : MathF.Round(v * _u);

    private Mask Draw(Action<Graphics> draw) => Mask.Draw(_s, draw);

    // ---- Laptop ----

    private Mask OpenLaptop() => Screen().Add(Base());

    private Mask Screen()
    {
        Rectangle outer = Rectangle.FromLTRB(E(2), E(2), _s - E(2), E(11));
        int radius = Small ? 0 : Math.Max(T, E(1.25f));
        return Ring(outer, radius);
    }

    private Mask Base()
    {
        Rectangle r = new(0, E(12), _s, 2 * T);
        if (Small)
        {
            // Skrå hjørner av hele piksler i stedet for uskarpe avrundinger.
            return Draw(g =>
            {
                g.FillRectangle(Brushes.White, r.Left, r.Top, r.Width, r.Height - 1);
                g.FillRectangle(Brushes.White, r.Left + 1, r.Bottom - 1, r.Width - 2, 1);
            });
        }

        float radius = r.Height / 2f;
        return Draw(g => g.FillPath(Brushes.White, RoundedRect(r, 0, 0, radius, radius)));
    }

    private Mask Sleep()
    {
        // Lukket lokk: et flatt omriss som ligger rett på foten, med plass til «Zzz» over.
        Rectangle lid = Rectangle.FromLTRB(E(1), E(12) - (3 * T), _s - E(1), E(12));
        Mask mask = Ring(lid, Small ? 0 : T).Add(Base());

        if (_s < 32)
        {
            // To bokstaver er det som får plass lesbart på 16–24 px.
            mask.Add(Z(E(9), 0, E(15) - E(9)));
            // Den lille må ha minst tre trinn i diagonalen, ellers leses den som «I».
            int small = E(8) - E(3);
            mask.Add(Z(E(3), lid.Top - T - small, small));
            return mask;
        }

        // «Zzz» i trapp: minst nede til venstre, størst oppe til høyre, over lokket.
        int height = lid.Top - T;
        int minimum = (2 * T) + 2;
        int w3 = (int)MathF.Round(height * 0.62f);
        int w1 = Math.Max(minimum, (int)MathF.Round(height * 0.36f));
        int w2 = Math.Max(w1 + 1, (int)MathF.Round(height * 0.45f));
        int gap = T + 1;
        int x3 = _s - E(1) - w3;
        int x2 = x3 - gap - w2;
        int x1 = x2 - gap - w1;
        int step = (height - w3) / 2;
        mask.Add(Z(x3, 0, w3));
        mask.Add(Z(x2, w3 + step - w2, w2));
        mask.Add(Z(x1, height - w1, w1));
        return mask;
    }

    /// <summary>En «Z» med øvre venstre hjørne (x0, y0) i piksler og like stor bredde og høyde.</summary>
    private Mask Z(int x0, int y0, int size)
    {
        int w = Math.Max((2 * T) + 2, size);
        int h = w;
        int t = T;
        return Draw(g =>
        {
            g.FillRectangle(Brushes.White, x0, y0, w, t);
            g.FillRectangle(Brushes.White, x0, y0 + h - t, w, t);
            int rows = h - (2 * t);
            if (Small)
            {
                // Trapp av hele piksler gir en skarp diagonal på små størrelser.
                for (int i = 0; i < rows; i++)
                {
                    float f = (i + 1f) / (rows + 1f);
                    int cx = x0 + w - t - (int)MathF.Round(f * (w - t), MidpointRounding.AwayFromZero);
                    g.FillRectangle(Brushes.White, cx, y0 + t + i, t, 1);
                }
            }
            else
            {
                float d = t * 1.35f;
                PointF[] diagonal =
                [
                    new(x0 + w - d, y0 + t),
                    new(x0 + w, y0 + t),
                    new(x0 + d, y0 + h - t),
                    new(x0, y0 + h - t),
                ];
                g.FillPolygon(Brushes.White, diagonal);
            }
        });
    }

    // ---- Merker nede til høyre ----

    private Mask WithBadge(Mask cut, Mask badge) => OpenLaptop().Subtract(cut).Add(badge);

    private Rectangle PadlockBody() => Rectangle.FromLTRB(E(10), E(11), _s, _s);

    private Mask Padlock()
    {
        Rectangle body = PadlockBody();
        int left = E(11);
        int right = _s - E(1);
        int top = E(8f);
        int t = T;

        Mask mask = Draw(g =>
        {
            float radius = Small ? 0 : E(1f);
            g.FillPath(Brushes.White, RoundedRect(body, radius, radius, radius, radius));

            if (Small)
            {
                g.FillRectangle(Brushes.White, left, top + t, t, body.Top - top - t);
                g.FillRectangle(Brushes.White, right - t, top + t, t, body.Top - top - t);
                g.FillRectangle(Brushes.White, left + t, top, right - left - (2 * t), t);
            }
        });

        if (!Small)
        {
            // Bøylen er et omriss med halvsirkel i toppen. Foten skjules av låskassen.
            Rectangle shackle = Rectangle.FromLTRB(left, top, right, body.Top + t);
            float r = shackle.Width / 2f;
            Rectangle inner = Rectangle.Inflate(shackle, -t, -t);
            float ri = inner.Width / 2f;
            mask.Add(Draw(g => g.FillPath(Brushes.White, RoundedRect(shackle, r, r, 0, 0)))
                .Subtract(Draw(g => g.FillPath(Brushes.White, RoundedRect(inner, ri, ri, 0, 0)))));
        }

        int holeW = (body.Width - t) % 2 == 0 ? t : t + 1;
        int holeH = Math.Max(1, E(1.25f));
        int holeX = body.Left + ((body.Width - holeW) / 2);
        int holeY = body.Top + ((body.Height - holeH) / 2);
        return mask.Subtract(Draw(g => g.FillRectangle(Brushes.White, holeX, holeY, holeW, holeH)));
    }

    private Mask PadlockCut()
    {
        Rectangle area = Rectangle.FromLTRB(E(10) - T, E(8f) - T, _s, _s);
        return Draw(g => g.FillRectangle(Brushes.White, area));
    }

    /// <summary>«?» i hele piksler for 16 og 20 px, der en skrå vektorstrek blir uskarp.</summary>
    private static readonly string[] SmallQuestion =
    [
        ".###.",
        "#...#",
        "....#",
        "...#.",
        "..#..",
        "..#..",
        ".....",
        "..#..",
    ];

    private Point SmallQuestionOrigin() => new(_s - 1 - SmallQuestion[0].Length, _s - 1 - SmallQuestion.Length);

    private Mask Question()
    {
        if (Small)
        {
            Point o = SmallQuestionOrigin();
            return Draw(g =>
            {
                for (int y = 0; y < SmallQuestion.Length; y++)
                {
                    for (int x = 0; x < SmallQuestion[y].Length; x++)
                    {
                        if (SmallQuestion[y][x] == '#')
                        {
                            g.FillRectangle(Brushes.White, o.X + x, o.Y + y, 1, 1);
                        }
                    }
                }
            });
        }

        int t = T;
        return Draw(g =>
        {
            using Pen pen = new(Color.White, t) { LineJoin = LineJoin.Round, StartCap = LineCap.Square, EndCap = LineCap.Flat };
            PointF[] hook =
            [
                new(L(10.5f), L(8.5f)),
                new(L(11.5f), L(7.5f)),
                new(L(13.5f), L(7.5f)),
                new(L(14.5f), L(8.5f)),
                new(L(14.5f), L(9.5f)),
                new(L(12.5f), L(11.5f)),
                new(L(12.5f), E(13f)),
            ];
            g.DrawLines(pen, hook);
            float c = L(12.5f) - (t / 2f);
            g.FillRectangle(Brushes.White, c, E(14f), t, t);
        });
    }

    private Mask QuestionCut()
    {
        Rectangle area = Small
            ? new Rectangle(SmallQuestionOrigin() - new Size(1, 1), new Size(_s, _s))
            : Rectangle.FromLTRB(E(10) - T, E(7) - T, _s, _s);
        return Draw(g => g.FillRectangle(Brushes.White, area));
    }

    // ---- Hjelpere ----

    /// <summary>Omriss av et rektangel med strektykkelse <see cref="T"/>.</summary>
    private Mask Ring(Rectangle outer, int radius)
    {
        Rectangle inner = Rectangle.Inflate(outer, -T, -T);
        int innerRadius = Math.Max(0, radius - T);
        Mask outside = Draw(g => g.FillPath(Brushes.White, RoundedRect(outer, radius, radius, radius, radius)));
        Mask hole = Draw(g => g.FillPath(Brushes.White, RoundedRect(inner, innerRadius, innerRadius, innerRadius, innerRadius)));
        return outside.Subtract(hole);
    }

    private static GraphicsPath RoundedRect(RectangleF r, float tl, float tr, float br, float bl)
    {
        GraphicsPath path = new();
        if (tl > 0) path.AddArc(r.Left, r.Top, 2 * tl, 2 * tl, 180, 90); else path.AddLine(r.Left, r.Top, r.Left, r.Top);
        if (tr > 0) path.AddArc(r.Right - (2 * tr), r.Top, 2 * tr, 2 * tr, 270, 90); else path.AddLine(r.Right, r.Top, r.Right, r.Top);
        if (br > 0) path.AddArc(r.Right - (2 * br), r.Bottom - (2 * br), 2 * br, 2 * br, 0, 90); else path.AddLine(r.Right, r.Bottom, r.Right, r.Bottom);
        if (bl > 0) path.AddArc(r.Left, r.Bottom - (2 * bl), 2 * bl, 2 * bl, 90, 90); else path.AddLine(r.Left, r.Bottom, r.Left, r.Bottom);
        path.CloseFigure();
        return path;
    }
}

/// <summary>Skriver ICO med PNG-kodede bilder (Vista-format).</summary>
internal static class IcoWriter
{
    private const int HeaderSize = 6;
    private const int EntrySize = 16;

    public static void Write(string path, IReadOnlyList<int> sizes, IReadOnlyList<byte[]> pngs)
    {
        int count = sizes.Count;
        int offset = HeaderSize + (EntrySize * count);
        using FileStream file = File.Create(path);
        Span<byte> header = stackalloc byte[HeaderSize];
        BinaryPrimitives.WriteUInt16LittleEndian(header[0..], 0);
        BinaryPrimitives.WriteUInt16LittleEndian(header[2..], 1);
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], (ushort)count);
        file.Write(header);

        Span<byte> entry = stackalloc byte[EntrySize];
        for (int i = 0; i < count; i++)
        {
            entry.Clear();
            entry[0] = (byte)sizes[i];
            entry[1] = (byte)sizes[i];
            entry[2] = 0;
            entry[3] = 0;
            BinaryPrimitives.WriteUInt16LittleEndian(entry[4..], 1);
            BinaryPrimitives.WriteUInt16LittleEndian(entry[6..], 32);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[8..], (uint)pngs[i].Length);
            BinaryPrimitives.WriteUInt32LittleEndian(entry[12..], (uint)offset);
            file.Write(entry);
            offset += pngs[i].Length;
        }

        foreach (byte[] png in pngs)
        {
            file.Write(png);
        }
    }
}

/// <summary>Sjekker at hver .ico i en mappe kan leses og har alle størrelsene.</summary>
internal static class IcoVerifier
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static bool Verify(string dir)
    {
        bool ok = true;
        string[] expected = [.. IconSpec.States.SelectMany(s => IconSpec.Themes.Select(t => IconSpec.FileName(s, t)))];
        foreach (string name in expected)
        {
            string path = Path.Combine(dir, name);
            if (!File.Exists(path))
            {
                Console.Error.WriteLine($"MANGLER {path}");
                ok = false;
                continue;
            }

            try
            {
                List<int> found = CheckFile(path);
                Console.WriteLine($"OK {name}: {string.Join(", ", found)}");
            }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentException or IOException)
            {
                Console.Error.WriteLine($"FEIL {name}: {ex.Message}");
                ok = false;
            }
        }

        Console.WriteLine(ok ? "Alle ikoner er gyldige." : "Noen ikoner er ugyldige.");
        return ok;
    }

    private static List<int> CheckFile(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        ReadOnlySpan<byte> span = data;
        if (BinaryPrimitives.ReadUInt16LittleEndian(span[0..]) != 0 || BinaryPrimitives.ReadUInt16LittleEndian(span[2..]) != 1)
        {
            throw new InvalidDataException("ugyldig ICONDIR");
        }

        int count = BinaryPrimitives.ReadUInt16LittleEndian(span[4..]);
        List<int> found = [];
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> entry = span.Slice(6 + (16 * i), 16);
            int size = entry[0] == 0 ? 256 : entry[0];
            int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]);
            int offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]);
            if (entry[1] != entry[0] || offset + length > data.Length)
            {
                throw new InvalidDataException($"ugyldig oppføring {i}");
            }

            ReadOnlySpan<byte> image = span.Slice(offset, length);
            if (!image[..8].SequenceEqual(PngSignature))
            {
                throw new InvalidDataException($"oppføring {i} er ikke PNG");
            }

            using (MemoryStream stream = new(data, offset, length))
            using (Image png = Image.FromStream(stream))
            {
                if (png.Width != size || png.Height != size)
                {
                    throw new InvalidDataException($"PNG i oppføring {i} er {png.Width}x{png.Height}, ventet {size}");
                }
            }

            using (Icon icon = new(path, size, size))
            {
                if (icon.Width != size || icon.Height != size)
                {
                    throw new InvalidDataException($"Icon({size}) ga {icon.Width}x{icon.Height}");
                }
            }

            found.Add(size);
        }

        if (!found.SequenceEqual(IconSpec.Sizes))
        {
            throw new InvalidDataException($"fant {string.Join(", ", found)}, ventet {string.Join(", ", IconSpec.Sizes)}");
        }

        return found;
    }
}

/// <summary>Forhåndsvisning: alle tilstander på lys og mørk oppgavelinje.</summary>
internal static class PreviewSheet
{
    private static readonly int[] PreviewSizes = IconSpec.Sizes;
    private const int Zoom = 4;
    private const int LabelWidth = 72;
    private const int Cell = 64;
    private const int RowHeight = 76;
    private const int HeaderHeight = 44;
    private const int Pad = 12;

    public static Bitmap Render()
    {
        int columns = PreviewSizes.Length + 1;
        int sectionWidth = LabelWidth + (columns * Cell) + Pad;
        int width = sectionWidth * IconSpec.Themes.Length;
        int height = HeaderHeight + (RowHeight * IconSpec.States.Length) + Pad;

        Bitmap sheet = new(width, height, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(sheet);
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        using Font title = new("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Point);
        using Font small = new("Segoe UI", 8f, FontStyle.Regular, GraphicsUnit.Point);

        for (int ti = 0; ti < IconSpec.Themes.Length; ti++)
        {
            IconTheme theme = IconSpec.Themes[ti];
            Color bg = IconSpec.Taskbar(theme);
            Color ink = IconSpec.Ink(theme);
            Color label = theme == IconTheme.Light ? Color.FromArgb(0x60, 0x60, 0x60) : Color.FromArgb(0xB0, 0xB0, 0xB0);
            int ox = ti * sectionWidth;

            using (SolidBrush bgBrush = new(bg))
            {
                g.FillRectangle(bgBrush, ox, 0, sectionWidth, height);
            }

            using SolidBrush inkBrush = new(ink);
            using SolidBrush labelBrush = new(label);
            string heading = theme == IconTheme.Light ? "light (lys oppgavelinje)" : "dark (mørk oppgavelinje)";
            g.DrawString(heading, title, inkBrush, ox + Pad, 6);

            for (int c = 0; c < columns; c++)
            {
                string text = c < PreviewSizes.Length ? $"{PreviewSizes[c]} px" : "16 px ×4";
                g.DrawString(text, small, labelBrush, ox + LabelWidth + (c * Cell), 24);
            }

            for (int si = 0; si < IconSpec.States.Length; si++)
            {
                IconState state = IconSpec.States[si];
                int top = HeaderHeight + (si * RowHeight);
                g.DrawString(state.ToString().ToLowerInvariant(), small, labelBrush, ox + Pad, top + 24);

                for (int c = 0; c < PreviewSizes.Length; c++)
                {
                    int size = PreviewSizes[c];
                    using Bitmap icon = IconPainter.Render(state, size, ink);
                    int x = ox + LabelWidth + (c * Cell);
                    int y = top + ((Cell - size) / 2);
                    g.DrawImageUnscaled(icon, x, y);
                }

                using Bitmap tiny = IconPainter.Render(state, 16, ink);
                int zx = ox + LabelWidth + (PreviewSizes.Length * Cell);
                g.DrawImage(tiny, new Rectangle(zx, top, 16 * Zoom, 16 * Zoom));
            }
        }

        return sheet;
    }
}
