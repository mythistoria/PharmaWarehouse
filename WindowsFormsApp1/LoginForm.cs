using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Окно авторизации.</summary>
    public class LoginForm : Form
    {
        private TextBox txtLogin;
        private TextBox txtPassword;

        /// <summary>Создаёт окно авторизации пользователя.</summary>
        public LoginForm()
        {
            Text = "Склад фармацевтической фирмы — вход";
            Font = Ui.DefaultFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(360, 250);

            Label title = new Label();
            title.Text = "Учёт склада фармацевтической фирмы";
            title.Font = new Font(Ui.DefaultFont.FontFamily, 12f, FontStyle.Bold);
            title.AutoSize = false;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.SetBounds(10, 15, 340, 30);
            Controls.Add(title);

            Label l1 = new Label();
            l1.Text = "Логин";
            l1.SetBounds(30, 65, 300, 20);
            Controls.Add(l1);

            txtLogin = new TextBox();
            txtLogin.SetBounds(30, 87, 300, 26);
            txtLogin.MaxLength = 50;
            Controls.Add(txtLogin);

            Label l2 = new Label();
            l2.Text = "Пароль";
            l2.SetBounds(30, 120, 300, 20);
            Controls.Add(l2);

            txtPassword = new TextBox();
            txtPassword.SetBounds(30, 142, 300, 26);
            txtPassword.UseSystemPasswordChar = true;
            txtPassword.MaxLength = 100;
            Controls.Add(txtPassword);

            Button btnLogin = new Button();
            btnLogin.Text = "Войти";
            btnLogin.SetBounds(30, 188, 140, 34);
            btnLogin.Click += BtnLogin_Click;
            Controls.Add(btnLogin);

            Button btnRegister = new Button();
            btnRegister.Text = "Регистрация";
            btnRegister.SetBounds(190, 188, 140, 34);
            btnRegister.Click += BtnRegister_Click;
            Controls.Add(btnRegister);

            AcceptButton = btnLogin;
        }

        private void BtnLogin_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            string password = txtPassword.Text;
            if (login.Length == 0 || password.Length == 0)
            {
                Ui.Warn("Введите логин и пароль.");
                return;
            }

            try
            {
                DataTable t = Db.Query(
                    "SELECT UserID, [Login], PasswordHash, Salt, UserRole, FullName FROM Users WHERE [Login] = ?", login);
                if (t.Rows.Count == 0 ||
                    !Security.Verify(password, Convert.ToString(t.Rows[0]["Salt"]), Convert.ToString(t.Rows[0]["PasswordHash"])))
                {
                    Ui.Error("Неверный логин или пароль.");
                    txtPassword.Clear();
                    txtPassword.Focus();
                    return;
                }

                DataRow r = t.Rows[0];
                Session.UserId = Convert.ToInt32(r["UserID"]);
                Session.Login = Convert.ToString(r["Login"]);
                Session.FullName = r["FullName"] is DBNull ? Session.Login : Convert.ToString(r["FullName"]);
                Session.Role = Convert.ToString(r["UserRole"]);
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Ui.Error("Ошибка при входе: " + ex.Message);
            }
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            using (RegisterForm f = new RegisterForm())
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    txtLogin.Text = f.RegisteredLogin;
                    txtPassword.Clear();
                    txtPassword.Focus();
                }
            }
        }
    }
}
