using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Formats.Nrbf;
using System.IO;
using System.Linq;

namespace _01_Yovchev_208;

// Read the original ArrayList as records. Never activate types named by an input file.
internal static class LegacyDrawing
{
    private static InvalidDataException Invalid() => new("Invalid legacy .my3d drawing.");

    internal static Drawing Read(Stream stream)
    {
        var root = NrbfDecoder.DecodeClassRecord(stream, leaveOpen: true);
        if (root.TypeName.FullName != "System.Collections.ArrayList") throw Invalid();

        var drawing = new Drawing();
        int remaining = Drawing.MaxPoints;
        foreach (var entry in Items(root, typeof(object[]), Drawing.MaxShapes))
        {
            MyShapes shape;
            switch (entry.TypeName.FullName)
            {
                case "_01_Yovchev_208.Cylinder":
                    shape = new Cylinder { center = Point(Field(entry, "center")), radius = entry.GetInt32("radius"), height = entry.GetInt32("height") };
                    break;
                case "_01_Yovchev_208.Sphere":
                    shape = new Sphere { center = Point(Field(entry, "center")), radius = entry.GetInt32("radius") };
                    break;
                case "_01_Yovchev_208.Polygon":
                    var points = Items(Field(entry, "points"), typeof(Point3D[]), remaining).Select(Point).ToList();
                    remaining -= points.Count;
                    shape = new Polygon { Points = points };
                    break;
                default:
                    throw Invalid();
            }

            var pen = Field(entry, "p1");
            var brush = Field(entry, "b1");
            shape.Line = new Stroke(Argb(Field(pen, "pen_color")), pen.GetSingle("pen_width"),
                (DashStyle)Field(pen, "pen_dash").GetInt32("value__"));
            var kind = brush.GetByte("index") switch
            {
                1 => FillKind.Solid,
                2 => FillKind.Gradient,
                3 => FillKind.Hatch,
                _ => throw Invalid()
            };
            shape.Paint = new Fill(Argb(Field(brush, "color1")), kind, Argb(Field(brush, "color2")),
                (HatchStyle)Field(brush, "hatchstyle").GetInt32("value__"));
            drawing.Shapes.Add(shape);
        }
        return drawing;
    }

    private static ClassRecord Field(ClassRecord record, string key) => record.GetClassRecord(key) ?? throw Invalid();

    private static IEnumerable<ClassRecord> Items(ClassRecord list, Type arrayType, int limit)
    {
        int count = list.GetInt32("_size");
        var items = list.GetArrayRecord("_items") ?? throw Invalid();
        if (count < 0 || count > limit || items.Rank != 1 || items.Lengths[0] < count
            || items.Lengths[0] > 2 * Drawing.MaxPoints) throw Invalid();
        var array = items.GetArray(arrayType);
        for (int i = 0; i < count; i++)
            yield return array.GetValue(i) as ClassRecord ?? throw Invalid();
    }

    private static Point3D Point(ClassRecord point) => new(point.GetInt32("X"), point.GetInt32("Y"), point.GetInt32("Z"));

    private static int Argb(ClassRecord color)
    {
        var known = (KnownColor)color.GetInt16("knownColor");
        return known == 0 ? (int)color.GetInt64("value") : Color.FromKnownColor(known).ToArgb();
    }
}
