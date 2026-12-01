using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Moq;
using ServiceHost;
using Xunit;

namespace Ecommerce.UnitTests.Infrastructure;

public class FileUploaderTests : IDisposable
{
    private readonly string _webRoot = Path.Combine(Path.GetTempPath(), "EcommerceFileUploaderTests", Guid.NewGuid().ToString("N"));
    private readonly FileUploader _uploader;

    public FileUploaderTests()
    {
        Directory.CreateDirectory(_webRoot);
        var environment = new Mock<IWebHostEnvironment>();
        environment.SetupGet(x => x.WebRootPath).Returns(_webRoot);
        _uploader = new FileUploader(environment.Object);
    }

    [Fact]
    public void Upload_WithNullOrEmptyFile_ReturnsEmptyPath()
    {
        Assert.Equal(string.Empty, _uploader.Upload(null!, "products"));
        Assert.Equal(string.Empty, _uploader.Upload(CreateFile("empty.png", Array.Empty<byte>()), "products"));
    }

    [Fact]
    public void Upload_RejectsUnsupportedExtension()
    {
        var file = CreateFile("payload.txt", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

        Assert.Throws<InvalidOperationException>(() => _uploader.Upload(file, "products"));
    }

    [Fact]
    public void Upload_RejectsContentWhoseSignatureDoesNotMatchExtension()
    {
        var file = CreateFile("photo.png", new byte[] { 0xFF, 0xD8, 0xFF, 0x00 });

        Assert.Throws<InvalidOperationException>(() => _uploader.Upload(file, "products"));
    }

    [Fact]
    public void Upload_RejectsPathTraversal()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        var file = CreateFile("photo.png", png);

        Assert.Throws<InvalidOperationException>(() => _uploader.Upload(file, "../outside"));
    }

    [Fact]
    public void Upload_RejectsFilesLargerThanFiveMegabytes()
    {
        var file = CreateFile("large.png", new byte[5 * 1024 * 1024 + 1]);

        Assert.Throws<InvalidOperationException>(() => _uploader.Upload(file, "products"));
    }

    [Fact]
    public void Upload_StoresValidPngUnderSanitizedDirectoryWithGeneratedName()
    {
        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4 };
        var file = CreateFile("my-photo.PNG", png);

        var relativePath = _uploader.Upload(file, "catalog/products");

        Assert.StartsWith("catalog/products/", relativePath);
        Assert.EndsWith(".png", relativePath);
        Assert.DoesNotContain("my-photo", relativePath);

        var absolutePath = Path.Combine(_webRoot, "ProductPictures",
            relativePath.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(absolutePath));
        Assert.Equal(png, File.ReadAllBytes(absolutePath));
    }

    private static IFormFile CreateFile(string fileName, byte[] bytes)
    {
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName);
    }

    public void Dispose()
    {
        if (Directory.Exists(_webRoot))
            Directory.Delete(_webRoot, recursive: true);
    }
}