namespace VetClinicSystem.Services;

public class PhotoStorage(IWebHostEnvironment env)
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxBytes = 2 * 1024 * 1024;

    private string Folder => Path.Combine(env.WebRootPath, "uploads", "pets");

    public async Task<ServiceResult<string>> SaveAsync(IFormFile file)
    {
        if (file.Length > MaxBytes)
            return ServiceResult<string>.Fail("Fotoğraf en fazla 2 MB olabilir.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension) || !file.ContentType.StartsWith("image/"))
            return ServiceResult<string>.Fail("Yalnızca JPG, PNG veya WEBP yüklenebilir.");

        Directory.CreateDirectory(Folder);
        // Dosya adı kullanıcıdan alınmaz; rastgele ad üretilir
        var fileName = $"{Guid.NewGuid():N}{extension}";
        await using var stream = File.Create(Path.Combine(Folder, fileName));
        await file.CopyToAsync(stream);

        return ServiceResult<string>.Ok($"/uploads/pets/{fileName}");
    }

    public void Delete(string? photoPath)
    {
        if (string.IsNullOrEmpty(photoPath)) return;

        // Path.GetFileName: veritabanındaki yoldan klasör dışına çıkılmasını engeller
        var fullPath = Path.Combine(Folder, Path.GetFileName(photoPath));
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}