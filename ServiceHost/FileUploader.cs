using _0_Framework.Application;

namespace ServiceHost;

public class FileUploader : IFileUploader
{
    private const long MaximumFileSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp"
    };

    private readonly IWebHostEnvironment _webHostEnvironment;

    public FileUploader(IWebHostEnvironment webHostEnvironment)
    {
        _webHostEnvironment = webHostEnvironment;
    }

    public string Upload(IFormFile file, string path)
    {
        if (file is null || file.Length == 0)
            return string.Empty;

        if (file.Length > MaximumFileSize)
            throw new InvalidOperationException("حجم فایل بیش از حد مجاز است.");

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            throw new InvalidOperationException("فرمت فایل مجاز نیست.");

        var signature = ReadSignature(file);
        if (!IsAllowedImage(signature, extension))
            throw new InvalidOperationException("محتوای فایل با فرمت تصویر اعلام‌شده مطابقت ندارد.");

        var safeSegments = ValidatePath(path);
        var webRoot = Path.GetFullPath(_webHostEnvironment.WebRootPath);
        var storageRoot = Path.GetFullPath(Path.Combine(webRoot, "ProductPictures"));
        var relativeDirectory = Path.Combine(safeSegments);
        var directory = Path.GetFullPath(Path.Combine(storageRoot, relativeDirectory));
        var rootPrefix = storageRoot.EndsWith(Path.DirectorySeparatorChar)
            ? storageRoot
            : storageRoot + Path.DirectorySeparatorChar;

        if (!directory.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("مسیر ذخیره فایل معتبر نیست.");

        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var filePath = Path.Combine(directory, fileName);

        using (var input = file.OpenReadStream())
        using (var output = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            input.CopyTo(output);
        }

        return string.Join("/", safeSegments.Append(fileName));
    }

    private static string[] ValidatePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("مسیر ذخیره فایل الزامی است.");

        var segments = path.Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0)
            throw new InvalidOperationException("مسیر ذخیره فایل معتبر نیست.");

        foreach (var segment in segments)
        {
            if (segment is "." or ".." ||
                segment.Any(c => !char.IsLetterOrDigit(c) && c != '-' && c != '_'))
                throw new InvalidOperationException("مسیر ذخیره فایل شامل کاراکتر غیرمجاز است.");
        }

        return segments;
    }

    private static byte[] ReadSignature(IFormFile file)
    {
        var buffer = new byte[12];
        using var stream = file.OpenReadStream();
        var read = stream.Read(buffer, 0, buffer.Length);
        return buffer.Take(read).ToArray();
    }

    private static bool IsAllowedImage(byte[] bytes, string extension)
    {
        if (extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            return bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;

        if (extension.Equals(".png", StringComparison.OrdinalIgnoreCase))
            return bytes.Length >= 8 &&
                   bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 &&
                   bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A;

        if (extension.Equals(".gif", StringComparison.OrdinalIgnoreCase))
            return bytes.Length >= 6 &&
                   System.Text.Encoding.ASCII.GetString(bytes, 0, 3) == "GIF";

        if (extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
            return bytes.Length >= 12 &&
                   System.Text.Encoding.ASCII.GetString(bytes, 0, 4) == "RIFF" &&
                   System.Text.Encoding.ASCII.GetString(bytes, 8, 4) == "WEBP";

        return false;
    }
}
