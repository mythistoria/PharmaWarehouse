namespace PharmaWarehouse.Application.Users
{
    /// <summary>Сохранённые данные пользователя для проверки учётных данных.</summary>
    public sealed class UserCredential
    {
        public int UserId { get; private set; }
        public string Login { get; private set; }
        public string PasswordHash { get; private set; }
        public string Salt { get; private set; }
        public string Role { get; private set; }
        public string FullName { get; private set; }

        public UserCredential(int userId, string login, string passwordHash, string salt, string role, string fullName)
        {
            UserId = userId;
            Login = login;
            PasswordHash = passwordHash;
            Salt = salt;
            Role = role;
            FullName = fullName;
        }
    }

    /// <summary>Нормализованные и подготовленные к сохранению данные нового пользователя.</summary>
    public sealed class RegisteredUserRecord
    {
        public string Login { get; private set; }
        public string PasswordHash { get; private set; }
        public string Salt { get; private set; }
        public string Role { get; private set; }
        public string FullName { get; private set; }
        public string Organization { get; private set; }

        public RegisteredUserRecord(string login, string passwordHash, string salt, string role,
            string fullName, string organization)
        {
            Login = login;
            PasswordHash = passwordHash;
            Salt = salt;
            Role = role;
            FullName = fullName;
            Organization = organization;
        }
    }

    /// <summary>Безопасные данные успешно аутентифицированного пользователя.</summary>
    public sealed class AuthenticatedUser
    {
        public int UserId { get; private set; }
        public string Login { get; private set; }
        public string FullName { get; private set; }
        public string Role { get; private set; }

        public AuthenticatedUser(int userId, string login, string fullName, string role)
        {
            UserId = userId;
            Login = login;
            FullName = fullName;
            Role = role;
        }
    }

    /// <summary>Данные формы регистрации нового обычного пользователя.</summary>
    public sealed class RegisterUserCommand
    {
        public string Login { get; private set; }
        public string Password { get; private set; }
        public string ConfirmPassword { get; private set; }
        public string FullName { get; private set; }
        public string Organization { get; private set; }

        public RegisterUserCommand(string login, string password, string confirmPassword,
            string fullName, string organization)
        {
            Login = login;
            Password = password;
            ConfirmPassword = confirmPassword;
            FullName = fullName;
            Organization = organization;
        }
    }

    /// <summary>Возникает, если логин уже занят.</summary>
    public sealed class DuplicateLoginException : System.Exception
    {
        public DuplicateLoginException(string message) : base(message) { }
    }
}
