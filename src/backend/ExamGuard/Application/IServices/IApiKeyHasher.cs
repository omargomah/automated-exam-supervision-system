namespace Application.IServices
{
    public interface IApiKeyHasher
    {
        string Hash(string plainKey);
        bool Verify(string plainKey, string storedHashHex);
    }
}
