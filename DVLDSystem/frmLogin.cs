using System;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Global;
using DVLDSystem_Business;

namespace DVLDSystem
{
    internal class frmLogin : Form
    {
        private readonly TextBox _user, _pass;
        private readonly CheckBox _remember;

        public frmLogin()
        {
            UI.SetupDialog(this, "DVLD - Login", 460, 400);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            UI.Header(this, "DVLD System", 80);
            UI.Lbl(this, "Driving & Vehicle License Department", 0, 90, 460).TextAlign = ContentAlignment.MiddleCenter;

            UI.Lbl(this, "User Name:", 50, 140);
            _user = UI.Txt(this, 160, 140, 240, 20);
            UI.Lbl(this, "Password:", 50, 185);
            _pass = UI.Txt(this, 160, 185, 240, 50);
            _pass.UseSystemPasswordChar = true;
            _remember = UI.Chk(this, "Remember me", 160, 225);

            Button login = UI.Btn(this, "Login", 160, 265, (s, e) => DoLogin(), 115, 40);
            UI.Btn(this, "Exit", 285, 265, (s, e) => { DialogResult = DialogResult.Cancel; Close(); }, 115, 40, false);
            AcceptButton = login;
            UI.Lbl(this, "Tip: default account is admin / admin123", 0, 335, 460).TextAlign = ContentAlignment.MiddleCenter;
            Controls[Controls.Count - 1].ForeColor = Color.Gray;

            Load += (s, e) =>
            {
                if (clsGlobal.GetStoredCredentials(out string u, out string p))
                {
                    _user.Text = u; _pass.Text = p; _remember.Checked = true;
                }
            };
        }

        private void DoLogin()
        {
            if (!clsUtil.TestDatabaseConnection(out string dbError))
            {
                UI.Error("Cannot connect to the database. Check the connection string in DVLDSystem.exe.config.\n\n" + dbError, "Database");
                return;
            }

            clsUser user = clsUser.Login(_user.Text, _pass.Text);
            if (user == null)
            {
                UI.Warn("Invalid user name or password.", "Login failed");
                _pass.Focus();
                _pass.SelectAll();
                return;
            }
            if (!user.IsActive)
            {
                UI.Warn("Your account is frozen. Please contact your administrator.", "Login failed");
                return;
            }

            if (_remember.Checked) clsGlobal.RememberCredentials(_user.Text.Trim(), _pass.Text);
            else clsGlobal.ForgetCredentials();

            clsGlobal.CurrentUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
