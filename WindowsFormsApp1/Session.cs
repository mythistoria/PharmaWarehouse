namespace WindowsFormsApp1
{
    /// <summary>Данные текущего авторизованного пользователя.</summary>
    public static class Session
    {
        /// <summary>Идентификатор авторизованного пользователя.</summary>
        public static int UserId;

        /// <summary>Логин авторизованного пользователя.</summary>
        public static string Login;

        /// <summary>Отображаемое имя авторизованного пользователя.</summary>
        public static string FullName;

        /// <summary>Роль авторизованного пользователя.</summary>
        public static string Role;

        /// <summary>Показывает, имеет ли текущая сессия роль администратора.</summary>
        public static bool IsAdmin
        {
            get { return Role == "admin"; }
        }

        /// <summary>Сбрасывает сведения об авторизованном пользователе.</summary>
        public static void Clear()
        {
            UserId = 0;
            Login = null;
            FullName = null;
            Role = null;
        }
    }
}
