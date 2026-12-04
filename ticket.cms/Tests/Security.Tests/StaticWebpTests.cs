using System.Buffers.Binary;
using System.ComponentModel.DataAnnotations;
using System.Net;
using Lib.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Minio;
using Minio.DataModel.Args;
using Model.CDN;
using Moq;
using Service.CDN;
using Service.CDN.Service;
using SkiaSharp;
using Xunit;

namespace Security.Tests;

public class StaticWebpTests
{
    private static byte[] EncodeWebp(bool lossless, bool alpha)
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(new SKColor(40, 80, 120, alpha ? (byte)128 : (byte)255));
        bitmap.SetPixel(1, 1, alpha ? SKColors.Transparent : SKColors.Red);
        using var pixels = bitmap.PeekPixels();
        using var encoded = pixels.Encode(new SKWebpEncoderOptions(
            lossless ? SKWebpEncoderCompression.Lossless : SKWebpEncoderCompression.Lossy, 80));
        Assert.NotNull(encoded);
        return encoded.ToArray();
    }

    private static byte[] Chunk(string type, byte[] payload)
    {
        var result = new byte[8 + payload.Length + (payload.Length & 1)];
        System.Text.Encoding.ASCII.GetBytes(type).CopyTo(result, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4, 4), (uint)payload.Length);
        payload.CopyTo(result, 8);
        return result;
    }

    private static byte[] Container(params byte[][] chunks)
    {
        var payload = chunks.SelectMany(chunk => chunk).ToArray();
        var result = new byte[12 + payload.Length];
        "RIFF"u8.CopyTo(result);
        BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4, 4), (uint)result.Length - 8);
        "WEBP"u8.CopyTo(result.AsSpan(8));
        payload.CopyTo(result, 12);
        return result;
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void StaticVariantsNormalizeToLosslessWebpAndPreserveDecodedPixels(bool lossless, bool alpha)
    {
        var source = EncodeWebp(lossless, alpha);
        var normalized = UploadContent.ValidateAndNormalize(source, ".webp");
        using var original = SKBitmap.Decode(source);
        using var decoded = SKBitmap.Decode(normalized);
        using var data = SKData.CreateCopy(normalized);
        using var codec = SKCodec.Create(data);
        Assert.Equal(SKEncodedImageFormat.Webp, codec.EncodedFormat);
        // SKCodec reports zero animation frames for a still image.
        Assert.Equal(0, codec.FrameCount);
        Assert.Equal(2, decoded.Width);
        Assert.Equal(2, decoded.Height);
        Assert.Equal(original.Pixels, decoded.Pixels);
        Assert.Equal("VP8L", System.Text.Encoding.ASCII.GetString(normalized, 12, 4));
        if (alpha)
        {
            Assert.Equal(0, decoded.GetPixel(1, 1).Alpha);
            Assert.InRange(decoded.GetPixel(0, 0).Alpha, (byte)1, (byte)254);
        }
    }

    [Fact]
    public void AlphaAfterImageWithoutExtendedAlphaFlagIsRejected()
    {
        var extended = new byte[] { 0, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var malformed = Container(Chunk("VP8X", extended), EncodeWebp(false, false)[12..],
            Chunk("ALPH", new byte[] { 0, 0, 0, 0, 0 }));
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(malformed, ".webp"));
    }

    [Fact]
    public async Task AlphaAfterImageIsRejectedByCdnWithoutStorageWrites()
    {
        var extended = new byte[] { 0, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var malformed = Container(Chunk("VP8X", extended), EncodeWebp(false, false)[12..],
            Chunk("ALPH", new byte[] { 0, 0, 0, 0, 0 }));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Minio:Bucket"] = "test-bucket", ["Minio:URL"] = "https://media.test"
        }).Build();
        Config.configuration = configuration;
        var storage = new Mock<IMinioClient>(MockBehavior.Strict);
        var file = new FormFile(new MemoryStream(malformed), 0, malformed.Length, "File", "image.webp")
        {
            Headers = new HeaderDictionary(), ContentType = "image/webp"
        };
        var result = await new CDNService(storage.Object, configuration).UploadObjectAsync(
            new UploadObjectRequestData { File = file, FilePath = "CMS-Editor" });
        Assert.Equal(Lib.Utils.Enum.EResponseCode.INPUT_EMPTY_OR_INVALID.Id, result.ResponseCode);
        storage.Verify(client => client.PutObjectAsync(It.IsAny<PutObjectArgs>(), It.IsAny<CancellationToken>()), Times.Never);
        storage.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("no-extended-header")]
    [InlineData("unset-alpha-flag")]
    [InlineData("after-image")]
    [InlineData("duplicate-alpha")]
    [InlineData("lossless-bitstream")]
    [InlineData("missing-alpha")]
    [InlineData("empty-alpha")]
    [InlineData("color-profile-after-alpha")]
    public void InvalidAlphaArrangementsAreRejectedBeforeDecoding(string arrangement)
    {
        var extended = new byte[] { 0x10, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var header = Chunk("VP8X", extended);
        var alpha = Chunk("ALPH", new byte[] { 0, 255, 128, 64, 0 });
        var image = EncodeWebp(false, false)[12..];
        var chunks = arrangement switch
        {
            "no-extended-header" => new[] { alpha, image },
            "unset-alpha-flag" => new[] { Chunk("VP8X", new byte[] { 0, 0, 0, 0, 1, 0, 0, 1, 0, 0 }), alpha, image },
            "after-image" => new[] { header, image, alpha },
            "duplicate-alpha" => new[] { header, alpha, alpha, image },
            "lossless-bitstream" => new[] { header, alpha, EncodeWebp(true, true)[12..] },
            "missing-alpha" => new[] { header, image },
            "empty-alpha" => new[] { header, Chunk("ALPH", Array.Empty<byte>()), image },
            "color-profile-after-alpha" => new[] { header, alpha, Chunk("ICCP", Array.Empty<byte>()), image },
            _ => throw new ArgumentOutOfRangeException(nameof(arrangement))
        };
        var error = Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(Container(chunks), ".webp"));
        Assert.Contains("alpha", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("before-alpha")]
    [InlineData("after-image")]
    public void ValidAlphaAllowsMetadataAndUnknownChunksOutOfOrder(string placement)
    {
        var source = AlphaContainerWithAncillaryChunks(placement);
        using var decoded = SKBitmap.Decode(UploadContent.ValidateAndNormalize(source, ".webp"));
        Assert.NotNull(decoded);
        Assert.Equal(2, decoded.Width);
        Assert.Equal(2, decoded.Height);
        Assert.Equal(new byte[] { 255, 128, 64, 0 }, decoded.Pixels.Select(pixel => pixel.Alpha).ToArray());
    }

    [Fact]
    public void ContainerValidationAllowsAncillaryChunksBetweenAlphaAndImage()
    {
        // The container rules allow this ordering; the current Skia decoder rejects it.
        // Exercise the production parser directly so its ALPH checks remain permissive.
        var validator = typeof(UploadContent).GetMethod("ValidateStaticWebpContainer",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        Assert.NotNull(validator);
        validator.Invoke(null, new object[] { AlphaContainerWithAncillaryChunks("between-alpha-and-image") });
    }

    private static byte[] AlphaContainerWithAncillaryChunks(string placement)
    {
        var extended = new byte[] { 0x1C, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var header = Chunk("VP8X", extended);
        var alpha = Chunk("ALPH", new byte[] { 0, 255, 128, 64, 0 });
        var image = EncodeWebp(false, false)[12..];
        // Little-endian TIFF with an empty IFD, XMP, and an unknown padded chunk.
        var ancillary = new[]
        {
            Chunk("EXIF", new byte[] { 0x49, 0x49, 42, 0, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0 }),
            Chunk("XMP ", "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"/>"u8.ToArray()),
            Chunk("TEST", new byte[] { 1 })
        };
        var chunks = placement switch
        {
            "before-alpha" => new[] { header }.Concat(ancillary).Concat(new[] { alpha, image }),
            "between-alpha-and-image" => new[] { header, alpha }.Concat(ancillary).Append(image),
            "after-image" => new[] { header, alpha, image }.Concat(ancillary),
            _ => throw new ArgumentOutOfRangeException(nameof(placement))
        };
        return Container(chunks.ToArray());
    }

    [Fact]
    public void ExtendedLosslessTransparencyDoesNotRequireAlphaChunk()
    {
        var extended = new byte[] { 0x10, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var source = Container(Chunk("VP8X", extended), EncodeWebp(true, true)[12..]);
        using var original = SKBitmap.Decode(source);
        using var decoded = SKBitmap.Decode(UploadContent.ValidateAndNormalize(source, ".webp"));
        Assert.Equal(original.Pixels, decoded.Pixels);
    }

    [Fact]
    public void WebpCannotMasqueradeAsExistingFormats()
    {
        var source = EncodeWebp(true, true);
        foreach (var extension in new[] { ".png", ".jpg", ".jpeg", ".svg" })
        {
            Assert.ThrowsAny<Exception>(() => UploadContent.ValidateAndNormalize(source, extension));
        }
        using var bitmap = new SKBitmap(2, 2);
        using var image = SKImage.FromBitmap(bitmap);
        foreach (var format in new[] { SKEncodedImageFormat.Png, SKEncodedImageFormat.Jpeg })
        {
            using var encoded = image.Encode(format, 90);
            Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(encoded.ToArray(), ".webp"));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void ActualAnimationIncludingOneFrameIsRejectedBeforeNormalization(int frames)
    {
        var extended = new byte[] { 0x02, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var frameHeader = new byte[16];
        frameHeader[6] = 1;
        frameHeader[9] = 1;
        frameHeader[12] = 100;
        var frame = Chunk("ANMF", frameHeader.Concat(EncodeWebp(false, false).Skip(12)).ToArray());
        var chunks = new[] { Chunk("VP8X", extended), Chunk("ANIM", new byte[6]) }
            .Concat(Enumerable.Repeat(frame, frames)).ToArray();
        var animated = Container(chunks);
        using var data = SKData.CreateCopy(animated);
        using var codec = SKCodec.Create(data);
        Assert.NotNull(codec);
        Assert.Equal(frames, codec.FrameCount);
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(animated, ".webp"));
    }

    [Theory]
    [InlineData("ANIM")]
    [InlineData("ANMF")]
    public void AnimationChunksAreRejectedEvenWithoutAnimationFlag(string type)
    {
        var source = EncodeWebp(true, false);
        var forged = Container(source[12..], Chunk(type, new byte[16]));
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(forged, ".webp"));
    }

    [Fact]
    public void AnimationFlagIsRejectedEvenWithoutAnimationChunks()
    {
        var extended = new byte[] { 0x02, 0, 0, 0, 1, 0, 0, 1, 0, 0 };
        var forged = Container(Chunk("VP8X", extended), EncodeWebp(true, false)[12..]);
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(forged, ".webp"));
    }

    [Fact]
    public void TruncationMalformedChunksTrailingPayloadAndCorruptBitstreamAreRejected()
    {
        var source = EncodeWebp(true, false);
        var corrupt = source.ToArray();
        Array.Fill(corrupt, (byte)0, 20, corrupt.Length - 20);
        var overflowing = source.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(overflowing.AsSpan(16, 4), uint.MaxValue);
        foreach (var bytes in new[]
        {
            Array.Empty<byte>(), "<html>spoofed</html>"u8.ToArray(), source[..10], source[..^1],
            source.Concat("<script/>"u8.ToArray()).ToArray(), corrupt, overflowing,
            Container(source[12..], source[12..]), Container(Chunk("VP8L", new byte[] { 1 })),
            Container(source[12..], new byte[] { 1, 2, 3, 4 })
        })
        {
            Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(bytes, ".webp"));
        }
        // A repaired RIFF length must not make a truncated bitstream acceptable.
        var truncated = source[..^6];
        BinaryPrimitives.WriteUInt32LittleEndian(truncated.AsSpan(4, 4), (uint)truncated.Length - 8);
        BinaryPrimitives.WriteUInt32LittleEndian(truncated.AsSpan(16, 4), (uint)truncated.Length - 20);
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(truncated, ".webp"));
    }

    [Fact]
    public void ByteAndPixelLimitsApplyBeforeAllocationOrDecode()
    {
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(new byte[UploadContent.MaxBytes + 1], ".webp"));
        var huge = EncodeWebp(true, false);
        // VP8L signature followed by packed 14-bit width/height, alpha and version.
        BinaryPrimitives.WriteUInt32LittleEndian(huge.AsSpan(21, 4), 8191u | (4095u << 14));
        using var data = SKData.CreateCopy(huge);
        using var codec = SKCodec.Create(data);
        Assert.Equal(8192, codec.Info.Width);
        Assert.Equal(4096, codec.Info.Height);
        Assert.Throws<InvalidDataException>(() => UploadContent.ValidateAndNormalize(huge, ".webp"));
    }

    [Theory]
    [InlineData("CMS-Editor")]
    [InlineData("Shows/SHOW_1")]
    [InlineData("Banner")]
    public async Task GeneralCdnWebpUploadUsesConsistentBytesMimeAndManagedReference(string folder)
    {
        var source = EncodeWebp(true, true);
        var file = new FormFile(new MemoryStream(source), 0, source.Length, "File", "image.webp")
        {
            Headers = new HeaderDictionary(), ContentType = "image/webp"
        };
        var request = new UploadObjectRequestData { File = file, FilePath = folder, AllowSvg = true };
        Assert.True(Validator.TryValidateProperty(file, new ValidationContext(request) { MemberName = "File" }, null));
        var client = new APIClient.Ticket.CDN.Models.ClientRequest.TicketAPIsCDN.UploadImageRequestData { File = file, FilePath = folder };
        Assert.True(Validator.TryValidateProperty(file, new ValidationContext(client) { MemberName = "File" }, null));
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Minio:Bucket"] = "test-bucket", ["Minio:URL"] = "https://media.test"
        }).Build();
        Config.configuration = configuration;
        using var handler = new StorageHandler();
        using var http = new HttpClient(handler);
        using var storage = new MinioClient().WithEndpoint("storage.test:9000").WithCredentials("test-access", "test-secret")
            .WithRegion("us-east-1").WithHttpClient(http).Build();
        var result = await new CDNService(storage, configuration).UploadObjectAsync(request);
        Assert.True(result.ResponseCode > 0, result.Description);
        Assert.Equal("image/webp", handler.Mime);
        Assert.NotNull(handler.Bytes);
        using var decoded = SKBitmap.Decode(handler.Bytes);
        Assert.Equal(0, decoded.GetPixel(1, 1).Alpha);
        Assert.EndsWith(".webp", handler.Path);
        Assert.Equal("https://media.test" + handler.Path, result.Extend);
        Assert.True(ContentSecurity.IsImageUrl(result.Extend, "https://media.test/test-bucket/Ticket/", allowWebp: true));
        Assert.False(ContentSecurity.IsImageUrl(result.Extend, "https://media.test/test-bucket/Ticket/"));
    }

    private sealed class StorageHandler : HttpMessageHandler
    {
        public string? Mime;
        public string? Path;
        public byte[]? Bytes;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Put)
            {
                Mime = request.Content!.Headers.ContentType?.MediaType;
                Path = request.RequestUri!.AbsolutePath;
                Bytes = await request.Content.ReadAsByteArrayAsync(cancellationToken);
            }
            var result = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("<LocationConstraint xmlns=\"http://s3.amazonaws.com/doc/2006-03-01/\">us-east-1</LocationConstraint>")
            };
            result.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue("\"test-etag\"");
            return result;
        }
    }
}
