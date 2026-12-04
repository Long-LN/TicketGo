using System.IO.Compression;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace Service.CDN
{
    public static class CareerCvContent
    {
        public const int MaxBytes = 10 * 1024 * 1024;

        public static byte[] Validate(byte[] content, string extension)
        {
            if (content.Length == 0 || content.Length > MaxBytes)
            {
                throw new InvalidDataException("Invalid CV size.");
            }
            if (extension == ".pdf")
            {
                return UploadContent.ValidateAndNormalize(content, extension);
            }
            if (extension == ".docx")
            {
                using var stream = new MemoryStream(content);
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                if (archive.GetEntry("[Content_Types].xml") == null || archive.GetEntry("word/document.xml") == null)
                {
                    throw new InvalidDataException("Invalid Word document.");
                }
                if (archive.Entries.Count > 1000 || archive.Entries.Sum(entry => entry.Length) > 50 * 1024 * 1024
                    || archive.Entries.Any(entry => entry.FullName.Contains("vbaProject", StringComparison.OrdinalIgnoreCase)
                        || entry.FullName.StartsWith("word/embeddings/", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidDataException("Unsupported Word document content.");
                }
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxBytes };
                using var typesStream = archive.GetEntry("[Content_Types].xml")!.Open();
                using var typesReader = XmlReader.Create(typesStream, settings);
                var types = XDocument.Load(typesReader);
                XNamespace packageNamespace = "http://schemas.openxmlformats.org/package/2006/content-types";
                if (types.Root?.Name != packageNamespace + "Types"
                    || !types.Descendants(packageNamespace + "Override").Any(element => (string?)element.Attribute("PartName") == "/word/document.xml"
                        && (string?)element.Attribute("ContentType") == "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml")
                    || types.Descendants().Attributes("ContentType").Any(attribute => attribute.Value.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase)
                        || attribute.Value.Contains("activeX", StringComparison.OrdinalIgnoreCase)))
                {
                    throw new InvalidDataException("Invalid Word content types.");
                }
                using var documentStream = archive.GetEntry("word/document.xml")!.Open();
                using var documentReader = XmlReader.Create(documentStream, settings);
                var document = XDocument.Load(documentReader);
                if (document.Root?.Name != XName.Get("document", "http://schemas.openxmlformats.org/wordprocessingml/2006/main"))
                {
                    throw new InvalidDataException("Invalid Word document XML.");
                }
                return content;
            }
            if (extension == ".doc" && content.AsSpan().StartsWith(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }))
            {
                var directoryNames = Encoding.Unicode.GetString(content);
                if (!directoryNames.Contains("WordDocument", StringComparison.Ordinal)
                    || directoryNames.Contains("VBA", StringComparison.OrdinalIgnoreCase)
                    || directoryNames.Contains("ObjectPool", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("Unsupported Word document content.");
                }
                return content;
            }
            throw new InvalidDataException("Invalid CV format.");
        }
    }
}
