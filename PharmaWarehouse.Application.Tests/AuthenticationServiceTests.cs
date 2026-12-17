using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PharmaWarehouse.Application.Users;

namespace PharmaWarehouse.Application.Tests
{
    [TestClass]
    public sealed class AuthenticationServiceTests
    {
        [TestMethod]
        public void Authenticate_ReturnsIdentityOnlyForValidCredentials()
        {
            FakeUserRepository repository = new FakeUserRepository();
            repository.ExistingUser = new UserCredential(17, "member", "hash:secret1", "salt", "user", null);
            AuthenticationService service = new AuthenticationService(repository, new FakePasswordHasher());

            AuthenticatedUser user = service.Authenticate(" member ", "secret1");

            Assert.AreEqual(17, user.UserId);
            Assert.AreEqual("member", repository.LastSearchedLogin);
            Assert.AreEqual("member", user.FullName);
            Assert.IsNull(service.Authenticate("member", "wrongpass"));
        }

        [TestMethod]
        public void Register_NormalizesInputAndAlwaysUsesUserRole()
        {
            FakeUserRepository repository = new FakeUserRepository();
            FakePasswordHasher hasher = new FakePasswordHasher();
            AuthenticationService service = new AuthenticationService(repository, hasher);

            string registeredLogin = service.Register(new RegisterUserCommand(
                "  new_user  ", "secret1", "secret1", "  Иван Иванов  ", "  Аптека  "));

            Assert.AreEqual("new_user", registeredLogin);
            Assert.AreEqual("new_user", repository.CreatedUser.Login);
            Assert.AreEqual("hash:secret1", repository.CreatedUser.PasswordHash);
            Assert.AreEqual("user", repository.CreatedUser.Role);
            Assert.AreEqual("Иван Иванов", repository.CreatedUser.FullName);
            Assert.AreEqual("Аптека", repository.CreatedUser.Organization);
        }

        [TestMethod]
        public void Register_RejectsDuplicateBeforeHashingOrPersistence()
        {
            FakeUserRepository repository = new FakeUserRepository();
            repository.ExistingUser = new UserCredential(1, "existing", "hash:secret1", "salt", "user", null);
            FakePasswordHasher hasher = new FakePasswordHasher();
            AuthenticationService service = new AuthenticationService(repository, hasher);

            Assert.ThrowsExactly<DuplicateLoginException>(() => service.Register(new RegisterUserCommand(
                "existing", "secret1", "secret1", "Иван Иванов", null)));
            Assert.IsNull(repository.CreatedUser);
            Assert.IsFalse(hasher.SaltCreated);
        }

        private sealed class FakeUserRepository : IUserRepository
        {
            public UserCredential ExistingUser { get; set; }
            public RegisteredUserRecord CreatedUser { get; private set; }
            public string LastSearchedLogin { get; private set; }

            public UserCredential FindByLogin(string login)
            {
                LastSearchedLogin = login;
                return ExistingUser != null && ExistingUser.Login == login ? ExistingUser : null;
            }

            public void Create(RegisteredUserRecord user)
            {
                CreatedUser = user;
            }
        }

        private sealed class FakePasswordHasher : IPasswordHasher
        {
            public bool SaltCreated { get; private set; }

            public string CreateSalt()
            {
                SaltCreated = true;
                return "salt";
            }

            public string Hash(string password, string salt)
            {
                return "hash:" + password;
            }

            public bool Verify(string password, string salt, string expectedHash)
            {
                return Hash(password, salt) == expectedHash;
            }
        }
    }
}
