using System;
using System.Text.RegularExpressions;

namespace PharmaWarehouse.Application.Users
{
    /// <summary>Проверяет учётные данные и регистрирует пользователей с ролью user.</summary>
    public sealed class AuthenticationService : IAuthenticationService
    {
        private readonly IUserRepository repository;
        private readonly IPasswordHasher passwordHasher;

        public AuthenticationService(IUserRepository repository, IPasswordHasher passwordHasher)
        {
            if (repository == null) throw new ArgumentNullException("repository");
            if (passwordHasher == null) throw new ArgumentNullException("passwordHasher");
            this.repository = repository;
            this.passwordHasher = passwordHasher;
        }

        public AuthenticatedUser Authenticate(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password)) return null;
            UserCredential user = repository.FindByLogin(login.Trim());
            if (user == null || !passwordHasher.Verify(password, user.Salt, user.PasswordHash)) return null;
            return new AuthenticatedUser(user.UserId, user.Login,
                user.FullName == null ? user.Login : user.FullName, user.Role);
        }

        public string Register(RegisterUserCommand command)
        {
            if (command == null) throw new ArgumentNullException("command");
            string login = command.Login == null ? string.Empty : command.Login.Trim();
            if (!Regex.IsMatch(login, "^[A-Za-z0-9_]{3,30}$"))
                throw new ArgumentException("Логин: от 3 до 30 символов, только латинские буквы, цифры и «_».", "command.Login");
            if (string.IsNullOrEmpty(command.Password) || command.Password.Length < 6 || command.Password.Length > 100)
                throw new ArgumentException("Пароль должен содержать от 6 до 100 символов.", "command.Password");
            if (!string.Equals(command.Password, command.ConfirmPassword, StringComparison.Ordinal))
                throw new ArgumentException("Пароли не совпадают.", "command.ConfirmPassword");

            string fullName = command.FullName == null ? string.Empty : command.FullName.Trim();
            if (fullName.Length == 0) throw new ArgumentException("Укажите ФИО.", "command.FullName");
            if (fullName.Length > 100) throw new ArgumentException("ФИО не должно превышать 100 символов.", "command.FullName");

            string organization = NormalizeOptional(command.Organization);
            if (organization != null && organization.Length > 100)
                throw new ArgumentException("Название организации не должно превышать 100 символов.", "command.Organization");
            if (repository.FindByLogin(login) != null)
                throw new DuplicateLoginException("Пользователь с таким логином уже существует.");

            string salt = passwordHasher.CreateSalt();
            RegisteredUserRecord user = new RegisteredUserRecord(login,
                passwordHasher.Hash(command.Password, salt), salt, "user", fullName, organization);
            repository.Create(user);
            return login;
        }

        private static string NormalizeOptional(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
