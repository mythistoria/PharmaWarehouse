namespace PharmaWarehouse.Application.Users
{
    /// <summary>Сценарии входа в систему и регистрации пользователя.</summary>
    public interface IAuthenticationService
    {
        AuthenticatedUser Authenticate(string login, string password);
        string Register(RegisterUserCommand command);
    }
}
