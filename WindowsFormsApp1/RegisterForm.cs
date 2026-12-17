using System;
using System.Drawing;
using System.Windows.Forms;
using PharmaWarehouse.Application.Users;

namespace WindowsFormsApp1
{
    /// <summary>Регистрация нового пользователя (роль «user»).</summary>
    public class RegisterForm : Form
    {
        private readonly IAuthenticationService authenticationService;
        private TextBox txtLogin, txtPassword, txtConfirm, txtFullName, txtOrg;

        /// <summary>Логин пользователя, успешно созданного в этом окне.</summary>
        public string RegisteredLogin { get; private set; }

        /// <summary>Создаёт окно регистрации обычного пользователя.</summary>
        public RegisterForm(IAuthenticationService authenticationService)
        {
            if (authenticationService == null) throw new ArgumentNullException("authenticationService");
            this.authenticationService = authenticationService;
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
            try
            {
                RegisteredLogin = authenticationService.Register(new RegisterUserCommand(
                    txtLogin.Text, txtPassword.Text, txtConfirm.Text, txtFullName.Text, txtOrg.Text));
                Ui.Info("Регистрация выполнена. Теперь можно войти.");
                DialogResult = DialogResult.OK;
            }
            catch (DuplicateLoginException ex)
            {
                Ui.Warn(ex.Message);
            }
            catch (ArgumentException ex)
            {
                Ui.Warn(ex.Message);
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось зарегистрировать пользователя: " + ex.Message);
            }
        }
    }
}
