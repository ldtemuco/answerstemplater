using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;

namespace AnswersTemplater;

public record Part(string Path, bool White, double Stroke, int Row);
public record Layout(double[][][] Rows, Part[] Parts);
public record Settings(string Date, string Title, string Exam, string Form, int Count, Color Ink);
public sealed class Page
{
    static readonly Layout template = Load();
    static Layout Load()
    {
        using var stream = typeof(Page).Assembly.GetManifestResourceStream(typeof(Page), "Templater.json");
        return JsonSerializer.Deserialize<Layout>(stream!)!;
    }
    static readonly Geometry[] paths = Array.ConvertAll(template.Parts, p =>
    {
        var g = Geometry.Parse("F1 " + p.Path); g.Freeze(); return g;
    });
    readonly List<(Geometry Shape, SolidColorBrush Ink, double Stroke)> items = new();


    private static readonly Typeface RobotoBold = new Typeface(
        new FontFamily(new Uri("pack://application:,,,/Assets/Fonts/"),"./#Roboto"),
        FontStyles.Normal,
        FontWeights.Bold,
        FontStretches.Normal
    );

    public Page(Settings settings, int[]? key, string identifier = "0000000000")
    {
       
        var brush = new SolidColorBrush(settings.Ink);
        items.Add((new RectangleGeometry(new Rect(0, 0, 612.12, 936.12)), Brushes.White, 0));
        for (int i = 0; i < paths.Length; i++)
        {
            var p = template.Parts[i];
            if (p.Row <= settings.Count) items.Add((paths[i], p.White ? Brushes.White : brush, p.Stroke));
        }      
        void Label(string value, double size, double x, double baseline, double max, bool center = true)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }

            var text = new FormattedText(
                value.ToUpperInvariant(),
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                RobotoBold,
                size,
                brush,
                1
            );

            if (text.Width > max)
            {
                text.SetFontSize(size * max / text.Width);
            }

            double positionX = center
                ? x - text.Width / 2
                : x;

            double positionY = baseline - text.Baseline;

            var geometry = text.BuildGeometry(
                new Point(positionX, positionY)
            );

            items.Add((geometry, brush, 0));
        }
        // Identificador
        Label(identifier, 11.04, 28.32, 38.76, 90, false);
        // Título
        Label(settings.Title, 14.04, 306, 41.64, 360);
        // Nombre de la evaluación
        Label(settings.Exam, 20.04, 306, 64.08, 416);
        // Número de forma
        Label("FORMA " + settings.Form, 27.96, 306, 95.78, 370);
        // Fecha de aplicación
        Label(settings.Date, 14.04, 28.32, 101.42, 90, false);
        if (key == null) return;
        for (int i = 0; i < settings.Count; i++)
        {
            if (key[i] < 0) continue;
            var xy = template.Rows[i][key[i]];
            items.Add((new EllipseGeometry(new Point(xy[0], xy[1]), 6.58, 6.58), Brushes.Black, 0));
        }
    }
    public DrawingImage Image()
    {
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
            foreach (var (g, b, w) in items)
                dc.DrawGeometry(w == 0 ? b : null, w == 0 ? null : new Pen(b, w), g);
        drawing.Freeze();
        return new DrawingImage(drawing);
    }

    // Vector outlines in PDF points. Use the same geometry as the WPF preview.
    public byte[] Pdf()
    {
        static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
        static string XY(Point p) => N(p.X) + " " + N(p.Y);
        var commands = new StringBuilder("1 0 0 -1 0 936.12 cm\n");
        foreach (var (shape, brush, width) in items)
        {
            var c = brush.Color;
            commands.Append($"{N(c.R / 255d)} {N(c.G / 255d)} {N(c.B / 255d)} ");
            commands.Append(width == 0 ? "rg\n" : "RG " + N(width) + " w\n");
            var path = shape.GetFlattenedPathGeometry(.025, ToleranceType.Absolute);
            foreach (var f in path.Figures)
            {
                commands.Append(XY(f.StartPoint) + " m\n");
                foreach (var segment in f.Segments)
                {
                    if (segment is PolyLineSegment line)
                        foreach (var point in line.Points) commands.Append(XY(point) + " l\n");
                    else if (segment is LineSegment simple) commands.Append(XY(simple.Point) + " l\n");
                    else throw new InvalidOperationException("Trayecto no compatible.");
                }
                if (f.IsClosed) commands.Append("h\n");
            }
            commands.Append(width > 0 ? "S\n" : path.FillRule == FillRule.EvenOdd ? "f*\n" : "f\n");
        }
        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        void Obj(string body)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{offsets.Count} 0 obj\n{body}\nendobj\n");
        }
        Obj("<< /Type /Catalog /Pages 2 0 R >>");
        Obj("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        Obj("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612.12 936.12] /Resources << >> /Contents 4 0 R >>");
        Obj($"<< /Length {commands.Length} >>\nstream\n{commands}endstream");
        int start = pdf.Length;
        pdf.Append("xref\n0 5\n0000000000 65535 f \n");
        foreach (int offset in offsets) pdf.Append($"{offset:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size 5 /Root 1 0 R >>\nstartxref\n{start}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
    public static void Preload()
    {
        _ = paths.Length;
    }

}
