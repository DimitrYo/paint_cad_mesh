using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace _01_Yovchev_208;

internal sealed class Drawing
{
    internal const int MaxPoints = 100_000;
    internal const int MaxShapes = 10_000;
    private const int MaxBytes = 16 * 1024 * 1024;
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    [JsonRequired] public int Version { get; init; } = 1;
    [JsonRequired] public List<MyShapes> Shapes { get; init; } = [];
    public Fill Background { get; set; } = new(Color.White.ToArgb());

    private void Validate()
    {
        if (Version != 1) throw new InvalidDataException("Unsupported drawing version.");
        if (Background?.Valid != true || Shapes == null || Shapes.Count > MaxShapes
            || Shapes.Any(s => s?.Valid != true || s.Line?.Valid != true || s.Paint?.Valid != true)
            || Shapes.OfType<Polygon>().Sum(p => p.Points.Count) > MaxPoints)
            throw new InvalidDataException("Invalid drawing geometry, style or size.");
    }

    internal static Drawing Load(string path, out bool imported)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > MaxBytes) throw new InvalidDataException("Drawing exceeds 16 MiB.");
        imported = System.Formats.Nrbf.NrbfDecoder.StartsWithPayloadHeader(stream);
        stream.Position = 0;
        try
        {
            var drawing = imported ? LegacyDrawing.Read(stream) : JsonSerializer.Deserialize<Drawing>(stream, Options);
            if (drawing == null) throw new InvalidDataException("Empty drawing.");
            drawing.Validate();
            return drawing;
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or System.Runtime.Serialization.SerializationException
            or InvalidCastException or KeyNotFoundException or ArgumentException or InvalidOperationException or OverflowException)
        {
            throw new InvalidDataException("The file is damaged or uses an unsupported drawing format.", ex);
        }
    }

    internal void Save(string path)
    {
        Validate();
        // Write next to the destination so replacement stays on the same volume.
        string temp = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), Path.GetRandomFileName());
        var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        try
        {
            using (stream)
            {
                JsonSerializer.Serialize(stream, this, Options);
                if (stream.Length > MaxBytes) throw new InvalidDataException("Drawing exceeds 16 MiB.");
                stream.Flush(true);
            }
            File.Move(temp, path, overwrite: true);
        }
        finally { File.Delete(temp); }
    }
}
