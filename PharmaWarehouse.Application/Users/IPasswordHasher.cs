namespace PharmaWarehouse.Application.Users
{
    /// <summary>Порт генерации соли, хеширования и проверки пароля.</summary>
    public interface IPasswordHasher
    {
        string CreateSalt();
        string Hash(string password, string salt);
        bool Verify(string password, string salt, string expectedHash);
    }
}
