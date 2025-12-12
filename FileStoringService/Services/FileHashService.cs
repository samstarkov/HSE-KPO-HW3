using FileStoringService.Services.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace FileStoringService.Services;

public class FileHashService : IFileHashService
{
    public string ComputeHash(string textContent)
    {
        if (string.IsNullOrEmpty(textContent))
            return string.Empty;

        byte[] contentBytes = Encoding.UTF8.GetBytes(textContent);
        using SHA256 hashAlgorithm = SHA256.Create();
        byte[] hashResult = hashAlgorithm.ComputeHash(contentBytes);
        return Convert.ToHexString(hashResult).ToLowerInvariant();
    }
}