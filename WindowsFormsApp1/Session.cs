namespace WindowsFormsApp1
{
    /// <summary>Данные текущего авторизованного пользователя.</summary>
    public static class Session
    {
        public static int UserId;
        public static string Login;
        public static string FullName;
        public static string Role;

        public static bool IsAdmin
        {
            get { return Role == "admin"; }
        }

        public static void Clear()
        {
            UserId = 0;
            Login = null;
            FullName = null;
            Role = null;
        }
    }
}
