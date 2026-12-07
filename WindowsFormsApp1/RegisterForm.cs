using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    /// <summary>Регистрация нового пользователя (роль «user»).</summary>
    public class RegisterForm : Form
    {
        private TextBox txtLogin, txtPassword, txtConfirm, txtFullName, txtOrg;

        /// <summary>Логин пользователя, успешно созданного в этом окне.</summary>
        public string RegisteredLogin;

        /// <summary>Создаёт окно регистрации обычного пользователя.</summary>
        public RegisterForm()
        {
            Text = "Регистрация";
            Font = Ui.DefaultFont;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(400, 330);

            txtLogin = AddRow("Логин (латиница, цифры, _)", 10, false);
            txtPassword = AddRow("Пароль (не менее 6 символов)", 65, true);
            txtConfirm = AddRow("Повтор пароля", 120, true);
            txtFullName = AddRow("ФИО", 175, false);
            txtOrg = AddRow("Организация (аптека, клиника)", 230, false);

            Button ok = new Button();
            ok.Text = "Зарегистрироваться";
            ok.SetBounds(30, 285, 180, 32);
            ok.Click += Ok_Click;
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Отмена";
            cancel.SetBounds(225, 285, 140, 32);
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private TextBox AddRow(string caption, int top, bool password)
        {
            Label l = new Label();
            l.Text = caption;
            l.AutoSize = true;
            l.Location = new Point(30, top);
            Controls.Add(l);

            TextBox t = new TextBox();
            t.SetBounds(30, top + 20, 340, 26);
            t.UseSystemPasswordChar = password;
            t.MaxLength = 100;
            Controls.Add(t);
            return t;
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            string login = txtLogin.Text.Trim();
            if (!Regex.IsMatch(login, "^[A-Za-z0-9_]{3,30}$"))
            {
                Ui.Warn("Логин: от 3 до 30 символов, только латинские буквы, цифры и «_».");
                return;
            }
            if (txtPassword.Text.Length < 6)
            {
                Ui.Warn("Пароль должен содержать не менее 6 символов.");
                return;
            }
            if (txtPassword.Text != txtConfirm.Text)
            {
                Ui.Warn("Пароли не совпадают.");
                return;
            }
            if (txtFullName.Text.Trim().Length == 0)
            {
                Ui.Warn("Укажите ФИО.");
                return;
            }

            try
            {
                if (Convert.ToInt32(Db.Scalar("SELECT COUNT(*) FROM Users WHERE [Login] = ?", login)) > 0)
                {
                    Ui.Warn("Пользователь с таким логином уже существует.");
                    return;
                }
                string salt = Security.NewSalt();
                Db.Exec("INSERT INTO Users ([Login], PasswordHash, Salt, UserRole, FullName, Organization) VALUES (?, ?, ?, ?, ?, ?)",
                    login, Security.Hash(txtPassword.Text, salt), salt, "user",
                    txtFullName.Text.Trim(), Ui.NullIfEmpty(txtOrg.Text));
                RegisteredLogin = login;
                Ui.Info("Регистрация выполнена. Теперь можно войти.");
                DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось зарегистрировать пользователя: " + ex.Message);
            }
        }
    }
}
