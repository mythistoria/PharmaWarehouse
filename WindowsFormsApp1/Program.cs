using System;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Точка входа и управление циклами авторизации приложения.</summary>
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Db.Initialize();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подготовить базу данных:\n\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            while (true)
            {
                using (LoginForm login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) break;
                }

                Form main;
                if (Session.IsAdmin) main = new AdminForm();
                else main = new UserForm();

                DialogResult result;
                using (main)
                {
                    result = main.ShowDialog();
                }
                Session.Clear();
                if (result != DialogResult.Retry) break; // Retry = «Выйти из учётной записи»
            }
        }
    }
}
