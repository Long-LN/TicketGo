using Lib.Utils;
using Service.CDN;
using SkiaSharp;
using PdfSharp.Pdf;
using Xunit;

namespace Security.Tests;

public class ContentSecurityTests
{
    public const string Root = "https://storage.example/bucket/Ticket/";

    [Theory]
    [InlineData("https://evil.example/Shows/a/x.jpg")]
    [InlineData("https://storage.example.evil/bucket/Ticket/Shows/a/x.jpg")]
    [InlineData("https://storage.example/bucket/Other/x.jpg")]
    [InlineData("https://storage.example/bucket/Ticket/../x.jpg")]
    [InlineData("https://storage.example/bucket/Ticket/Shows/%2e%2e/x.jpg")]
    [InlineData("https://storage.example/bucket/Ticket/Shows/a/x.jpg?download=1")]
    [InlineData("https://user@storage.example/bucket/Ticket/Shows/a/x.jpg")]
    [InlineData("javascript:alert(1)")]
    [InlineData("//storage.example/bucket/Ticket/Shows/a/x.jpg")]
    public void RejectsUntrustedMediaUrls(string url)
    {
        Assert.False(ContentSecurity.IsImageUrl(url, Root));
    }

    [Theory]
    [InlineData("../Contracts")]
    [InlineData("Pentest/POC")]
    [InlineData("Shows/../Contracts")]
    [InlineData("Shows/a/b")]
    [InlineData("Shows/a%2fb")]
    public void RejectsArbitraryFolders(string folder)
    {
        Assert.False(ContentSecurity.IsAllowedFolder(folder));
    }

    [Fact]
    public void AcceptsSupportedMediaAndTrailerUrls()
    {
        Assert.True(ContentSecurity.IsImageUrl(Root + "Shows/S1/file.png", Root));
        Assert.True(ContentSecurity.IsTrailerUrl("https://www.youtube.com/watch?v=dQw4w9WgXcQ", Root));
        Assert.True(ContentSecurity.IsTrailerUrl("https://youtu.be/dQw4w9WgXcQ", Root));
        Assert.True(ContentSecurity.IsTrailerUrl(Root + "Shows/S1/file.mp4", Root));
        Assert.False(ContentSecurity.IsTrailerUrl("https://www.youtube.com.evil/embed/dQw4w9WgXcQ", Root));
        Assert.False(ContentSecurity.IsTrailerUrl("https://evil.example/trailer.html", Root));
        Assert.False(ContentSecurity.IsAllowedFolder("Contracts"));
        Assert.False(ContentSecurity.IsAllowedFolder("Receipts"));
        Assert.True(ContentSecurity.IsAllowedFolder("Shows/SHOW-2026"));
        Assert.True(ContentSecurity.IsAllowedFolder("Capability"));
    }

    [Theory]
    [InlineData("<script>alert(1)</script><p>Safe <b>text</b></p>")]
    [InlineData("<img src=x onerror=alert(1)><p>Safe <b>text</b></p>")]
    [InlineData("<a href='jav&#x61;script:alert(1)'>click</a><p>Safe <b>text</b></p>")]
    [InlineData("<svg onload=alert(1)></svg><p>Safe <b>text</b></p>")]
    [InlineData("<iframe srcdoc='<script>alert(1)</script>'></iframe><p>Safe <b>text</b></p>")]
    public void SanitizesActiveHtmlButPreservesFormatting(string input)
    {
        var output = ContentSecurity.SanitizeHtml(input);
        Assert.DoesNotContain("<script", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("onerror", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("javascript:", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<svg", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<iframe", output, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("<p>Safe <b>text</b></p>", output);
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("abcdefghijkl")]
    [InlineData("Abcdefgh1234")]
    [InlineData(" Abcdefgh123!")]
    public void RejectsWeakPasswords(string password) => Assert.False(ContentSecurity.IsStrongPassword(password));

    [Fact]
    public void AcceptsStrongPassword() => Assert.True(ContentSecurity.IsStrongPassword("Abcdefgh123!" + "X"));

    [Theory]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".pdf")]
    [InlineData(".html")]
    public void RejectsHtmlDisguisedAsFile(string extension)
    {
        Assert.ThrowsAny<Exception>(() => UploadContent.ValidateAndNormalize("<html><script>alert(1)</script></html>"u8.ToArray(), extension));
    }

    [Fact]
    public void ReencodesImageAndRemovesAppendedPayload()
    {
        using var bitmap = new SKBitmap(2, 2);
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        var bytes = png.ToArray().Concat("<script>alert(1)</script>"u8.ToArray()).ToArray();
        var clean = UploadContent.ValidateAndNormalize(bytes, ".png");
        Assert.DoesNotContain("<script", System.Text.Encoding.UTF8.GetString(clean));
        using var decoded = SKBitmap.Decode(clean);
        Assert.Equal(2, decoded.Width);
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(bytes, ".jpg"));
    }

    [Fact]
    public void RejectsActivePdfAndAcceptsOrdinaryPdf()
    {
        using var document = new PdfDocument();
        document.AddPage();
        using var safe = new MemoryStream();
        document.Save(safe, false);
        Assert.NotEmpty(UploadContent.ValidateAndNormalize(safe.ToArray(), ".pdf"));
        using var activeDocument = new PdfDocument();
        activeDocument.AddPage();
        var action = new PdfDictionary(activeDocument);
        action.Elements.SetName("/S", "/JavaScript");
        action.Elements.SetString("/JS", "app.alert(1)");
        activeDocument.Internals.Catalog.Elements["/OpenAction"] = action;
        using var unsafePdf = new MemoryStream();
        activeDocument.Save(unsafePdf, false);
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(unsafePdf.ToArray(), ".pdf"));
    }
}
