using PdfSharp.Pdf;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using SkiaSharp;
using System.Buffers.Binary;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Service.CDN;

public static class UploadContent
{
    public const long MaxBytes = 20 * 1024 * 1024;

    // Decode and rewrite images so metadata and appended payloads never reach storage.
    public static byte[] ValidateAndNormalize(byte[] bytes, string extension)
    {
        if (bytes.Length == 0 || bytes.LongLength > MaxBytes)
        {
            throw new InvalidDataException("File must be between 1 byte and 20 MB.");
        }
        if (extension == ".svg")
        {
            ValidateStaticSvg(bytes);
            return bytes;
        }
        if (extension == ".webp")
        {
            // Check animation and container integrity before decoding/re-encoding.
            ValidateStaticWebpContainer(bytes);
        }
        if (extension is ".jpg" or ".jpeg" or ".png" or ".webp")
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data);
            var format = extension == ".webp" ? SKEncodedImageFormat.Webp
                : extension == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
            if (codec == null || codec.EncodedFormat != format || codec.Info.Width <= 0 || codec.Info.Height <= 0
                || (long)codec.Info.Width * codec.Info.Height > 25_000_000
                || extension == ".webp" && codec.FrameCount > 1)
            {
                throw new InvalidDataException("Invalid image format or dimensions.");
            }
            using var bitmap = new SKBitmap(new SKImageInfo(codec.Info.Width, codec.Info.Height));
            if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success)
            {
                throw new InvalidDataException("Incomplete image.");
            }
            using var image = SKImage.FromBitmap(bitmap);
            // SkiaSharp uses lossless WebP at quality 100, retaining alpha.
            using var encoded = image.Encode(format, extension == ".webp" ? 100 : 90);
            if (encoded == null || extension == ".webp" && encoded.Size > MaxBytes)
            {
                throw new InvalidDataException("Image cannot be normalized within the file size limit.");
            }
            return encoded.ToArray();
        }
        if (extension != ".pdf" || bytes.Length < 8 || !bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8))
        {
            throw new InvalidDataException("Only JPEG, PNG, static WebP, restricted SVG and PDF files are supported.");
        }

        using var input = new MemoryStream(bytes);
        using var document = PdfReader.Open(input, PdfDocumentOpenMode.Import);
        if (document.PageCount == 0 || document.SecuritySettings.IsEncrypted)
            throw new InvalidDataException("Empty or encrypted PDF is not supported.");
        // Walk parsed objects (including compressed objects and escaped names), not raw text.
        var pending = new Stack<PdfItem>(document.Internals.GetAllObjects());
        var visited = new HashSet<PdfItem>(ReferenceEqualityComparer.Instance);
        var forbidden = new HashSet<string>(StringComparer.Ordinal)
        {
            "/A", "/AA", "/OpenAction", "/JS", "/JavaScript", "/Launch", "/EmbeddedFiles",
            "/EF", "/AF", "/RichMediaContent", "/RichMediaSettings", "/XFA", "/AcroForm"
        };
        while (pending.TryPop(out var item))
        {
            if (!visited.Add(item)) continue;
            if (item is PdfReference reference) pending.Push(reference.Value);
            else if (item is PdfDictionary dictionary)
            {
                foreach (var entry in dictionary.Elements)
                {
                    if (forbidden.Contains(entry.Key))
                        throw new InvalidDataException("PDF actions, forms and attachments are not allowed.");
                    pending.Push(entry.Value);
                }
            }
            else if (item is PdfArray array)
                foreach (var value in array.Elements) pending.Push(value);
        }
        return bytes;
    }

    private static void ValidateStaticWebpContainer(byte[] bytes)
    {
        if (bytes.Length < 20 || !bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8)
            || !bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8)
            || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(4, 4)) != bytes.Length - 8)
        {
            throw new InvalidDataException("Invalid WebP container.");
        }

        var imageChunks = 0;
        var alphaExpected = false;
        var hasAlpha = false;
        for (var offset = 12; offset < bytes.Length;)
        {
            if (bytes.Length - offset < 8)
            {
                throw new InvalidDataException("Incomplete WebP chunk header.");
            }
            var type = bytes.AsSpan(offset, 4);
            var length = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(offset + 4, 4));
            var next = (long)offset + 8 + length + (length & 1);
            if (next > bytes.Length || (length & 1) != 0 && bytes[(int)next - 1] != 0)
            {
                throw new InvalidDataException("Incomplete or invalid WebP chunk.");
            }
            if (type.SequenceEqual("ANIM"u8) || type.SequenceEqual("ANMF"u8))
            {
                throw new InvalidDataException("Animated WebP is not supported.");
            }
            if (type.SequenceEqual("VP8X"u8))
            {
                if (offset != 12 || length != 10 || (bytes[offset + 8] & 0xC3) != 0
                    || bytes[offset + 9] != 0 || bytes[offset + 10] != 0 || bytes[offset + 11] != 0)
                {
                    throw new InvalidDataException("Invalid or animated WebP extended header.");
                }
                alphaExpected = (bytes[offset + 8] & 0x10) != 0;
            }
            if (type.SequenceEqual("ALPH"u8))
            {
                if (!alphaExpected || hasAlpha || imageChunks != 0 || length == 0)
                {
                    throw new InvalidDataException("Invalid WebP alpha chunk context, order or signaling.");
                }
                hasAlpha = true;
            }
            if (type.SequenceEqual("ICCP"u8) && hasAlpha)
            {
                throw new InvalidDataException("WebP color profile must precede alpha data.");
            }
            if (type.SequenceEqual("VP8 "u8) || type.SequenceEqual("VP8L"u8))
            {
                // ALPH belongs before lossy VP8; VP8L carries its own alpha data.
                // Metadata and unknown chunks may intervene without changing this order.
                if (type.SequenceEqual("VP8L"u8) ? hasAlpha : hasAlpha != alphaExpected)
                {
                    throw new InvalidDataException("WebP alpha data does not match the image bitstream.");
                }
                imageChunks++;
            }
            offset = (int)next;
        }
        if (imageChunks != 1)
        {
            throw new InvalidDataException("WebP must contain one static image.");
        }
    }

    // Reject unsupported/active XML rather than sanitize it or change the uploaded drawing.
    private static void ValidateStaticSvg(byte[] bytes)
    {
        const string svgNamespace = "http://www.w3.org/2000/svg";
        const string xlinkNamespace = "http://www.w3.org/1999/xlink";
        using var input = new MemoryStream(bytes);
        using var reader = XmlReader.Create(input, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxBytes
        });
        var document = XDocument.Load(reader);
        if (document.Root?.Name != XName.Get("svg", svgNamespace)
            || document.DescendantNodes().OfType<XProcessingInstruction>().Any())
        {
            throw new InvalidDataException("Invalid SVG document.");
        }
        var elements = new HashSet<string>(StringComparer.Ordinal)
        {
            "svg", "g", "defs", "symbol", "use", "path", "rect", "circle", "ellipse", "line", "polyline", "polygon",
            "text", "tspan", "textPath", "title", "desc", "linearGradient", "radialGradient", "stop", "clipPath", "mask", "pattern", "marker"
        };
        var presentation = new HashSet<string>(StringComparer.Ordinal)
        {
            "fill", "fill-opacity", "fill-rule", "stroke", "stroke-width", "stroke-opacity", "stroke-linecap", "stroke-linejoin",
            "stroke-miterlimit", "stroke-dasharray", "stroke-dashoffset", "opacity", "color", "font-family", "font-size", "font-weight",
            "font-style", "text-anchor", "dominant-baseline", "stop-color", "stop-opacity", "clip-path", "clip-rule", "mask", "display", "visibility"
        };
        var attributes = new HashSet<string>(StringComparer.Ordinal)
        {
            "id", "class", "version", "width", "height", "viewBox", "preserveAspectRatio", "x", "y", "x1", "y1", "x2", "y2", "dx", "dy",
            "cx", "cy", "r", "rx", "ry", "d", "points", "transform", "pathLength", "textLength", "lengthAdjust", "rotate", "startOffset",
            "gradientUnits", "gradientTransform", "spreadMethod", "offset", "fx", "fy", "fr", "clipPathUnits", "maskUnits", "maskContentUnits",
            "patternUnits", "patternContentUnits", "patternTransform", "markerUnits", "markerWidth", "markerHeight", "refX", "refY", "orient", "href", "style"
        };
        attributes.UnionWith(presentation);
        const string presentationValue = @"\A(?:[A-Za-z0-9_#.,%+\-\s]|(?:rgb|rgba|hsl|hsla)\([0-9.,%+\-\s]*\)|url\(#[A-Za-z_][A-Za-z0-9_.-]*\))*\z";
        foreach (var element in document.Root.DescendantsAndSelf())
        {
            if (element.Name.NamespaceName != svgNamespace || !elements.Contains(element.Name.LocalName))
            {
                throw new InvalidDataException("Only static SVG drawing elements are supported.");
            }
            foreach (var attribute in element.Attributes())
            {
                if (attribute.IsNamespaceDeclaration)
                {
                    continue;
                }
                var name = attribute.Name.LocalName;
                if (!attributes.Contains(name)
                    || attribute.Name.NamespaceName.Length > 0 && !(name == "href" && attribute.Name.NamespaceName == xlinkNamespace))
                {
                    throw new InvalidDataException("Unsupported SVG attribute.");
                }
                if (name == "href" && !Regex.IsMatch(attribute.Value, @"\A#[A-Za-z_][A-Za-z0-9_.-]*\z")
                    || presentation.Contains(name) && !Regex.IsMatch(attribute.Value, presentationValue))
                {
                    throw new InvalidDataException("External SVG resources are not supported.");
                }
                if (name == "style")
                {
                    foreach (var declaration in attribute.Value.Split(';', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var separator = declaration.IndexOf(':');
                        if (separator < 1 || !presentation.Contains(declaration[..separator].Trim())
                            || !Regex.IsMatch(declaration[(separator + 1)..].Trim(), presentationValue))
                        {
                            throw new InvalidDataException("Unsupported SVG style.");
                        }
                    }
                }
            }
        }
    }
}
