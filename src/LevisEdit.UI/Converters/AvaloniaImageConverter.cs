using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using LevisEdit.Document;

namespace LevisEdit.UI.Converters;

public static class AvaloniaImageConverter
{
    public static bool TryCreateAvaloniaImage(
        TemporaryImageWord tempWord,
        out IImage? image,
        out Size size)
    {
        image = null;
        size = default;

        using BinaryReader? reader = tempWord.Bytes;
        if (reader is null)
        {
            return false;
        }

        try
        {
            long remaining = reader.BaseStream.CanSeek
                ? reader.BaseStream.Length - reader.BaseStream.Position
                : -1;

            byte[] buffer = remaining > 0
                ? reader.ReadBytes((int)remaining)
                : ReadAllBytes(reader);

            if (buffer.Length == 0)
            {
                return false;
            }

            using var ms = new MemoryStream(buffer, writable: false);
            var bitmap = new Bitmap(ms);

            double width = tempWord.Style?.Width > 0
                ? tempWord.Style.Width
                : bitmap.Size.Width;

            double height = tempWord.Style?.Height > 0
                ? tempWord.Style.Height
                : bitmap.Size.Height;

            image = bitmap;
            size = new Size(Math.Max(0, width), Math.Max(0, height));
            return true;
        }
        catch
        {
            image = null;
            size = default;
            return false;
        }
    }

    private static byte[] ReadAllBytes(BinaryReader reader)
    {
        using var ms = new MemoryStream();
        var chunk = new byte[8192];
        int read;
        while ((read = reader.Read(chunk, 0, chunk.Length)) > 0)
        {
            ms.Write(chunk, 0, read);
        }

        return ms.ToArray();
    }
}