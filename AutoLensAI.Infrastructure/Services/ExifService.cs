using AutoLensAI.Core.Interfaces;
using MetadataExtractor;
using MetadataExtractor.Formats.Exif;

namespace AutoLensAI.Infrastructure.Services;

public class ExifService : IExifService
{
    public ExifResult ReadExif(Stream imageStream, string mimeType)
    {
        if (!mimeType.Contains("jpeg") && !mimeType.Contains("jpg"))
            return new ExifResult(false, false, null, null, "Non-JPEG: no EXIF expected");

        try
        {
            imageStream.Position = 0;
            var dirs = ImageMetadataReader.ReadMetadata(imageStream);

            var ifd0   = dirs.OfType<ExifIfd0Directory>().FirstOrDefault();
            var subIfd = dirs.OfType<ExifSubIfdDirectory>().FirstOrDefault();
            var gps    = dirs.OfType<GpsDirectory>().FirstOrDefault();

            bool hasExif = ifd0 is not null || subIfd is not null;
            bool hasGps  = gps is not null && gps.TagCount > 0;

            string? camera = null;
            if (ifd0 is not null)
            {
                var make  = ifd0.GetDescription(ExifIfd0Directory.TagMake)  ?? "";
                var model = ifd0.GetDescription(ExifIfd0Directory.TagModel) ?? "";
                if (!string.IsNullOrWhiteSpace(make) || !string.IsNullOrWhiteSpace(model))
                    camera = $"{make} {model}".Trim();
            }

            DateTime? captured = null;
            if (subIfd is not null && subIfd.TryGetDateTime(ExifSubIfdDirectory.TagDateTimeOriginal, out var dt))
                captured = dt;

            string reason = hasExif
                ? $"EXIF present{(hasGps ? " + GPS" : "")}. Camera: {camera ?? "unknown"}"
                : "No EXIF — possible screenshot or downloaded image";

            return new ExifResult(hasExif, hasGps, camera, captured, reason);
        }
        catch
        {
            return new ExifResult(false, false, null, null, "Could not parse EXIF");
        }
    }
}
