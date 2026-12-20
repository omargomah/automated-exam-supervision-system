using System.Security.Cryptography;
using System.Text;
using Application.IServices;

namespace Infrastructure.Services
{
    public sealed class Sha256ApiKeyHasher : IApiKeyHasher
    {
        public string Hash(string plainKey)
        {
            byte[] hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(plainKey));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        public bool Verify(string plainKey, string storedHashHex)
        {
            if (string.IsNullOrEmpty(plainKey) || string.IsNullOrEmpty(storedHashHex))
            {
                return false;
            }

            string computedHashHex = Hash(plainKey);
            byte[] computedBytes = Encoding.ASCII.GetBytes(computedHashHex);
            byte[] storedBytes = Encoding.ASCII.GetBytes(storedHashHex.ToLowerInvariant());

            if (computedBytes.Length != storedBytes.Length)
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(computedBytes, storedBytes);
        }
    }
}
