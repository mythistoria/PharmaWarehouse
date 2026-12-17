namespace PharmaWarehouse.Application.Users
{
    /// <summary>Порт поиска и сохранения учётных записей.</summary>
    public interface IUserRepository
    {
        UserCredential FindByLogin(string login);
        void Create(RegisteredUserRecord user);
    }
}
