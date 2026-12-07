using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Controls;
using DVLDSystem.Global;
using DVLDSystem_Business;

namespace DVLDSystem.Users
{
    internal class frmListUsers : Form
    {
        private readonly ctrlDataList _list = new ctrlDataList { Dock = DockStyle.Fill };

        public frmListUsers()
        {
            Text = "Manage Users";
            Size = new Size(1000, 600);
            StartPosition = FormStartPosition.CenterParent;
            Font = UI.Normal;
            BackColor = UI.Back;
            Controls.Add(_list);
            UI.Header(this, "Manage Users");

            _list.AddButton("+ Add User", (s, e) => AddNew());
            var menu = new ContextMenuStrip();
            menu.Items.Add("Show Details", null, (s, e) => ShowDetails());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Add New User", null, (s, e) => AddNew());
            menu.Items.Add("Edit", null, (s, e) => Edit());
            var freeze = menu.Items.Add("Freeze / Activate", null, (s, e) => ToggleActive());
            menu.Items.Add("Delete", null, (s, e) => Delete());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Change Password", null, (s, e) =>
            {
                if (_list.SelectedID > 0) using (var f = new frmChangePassword(_list.SelectedID)) f.ShowDialog(this);
            });
            menu.Opening += (s, e) =>
            {
                object active = _list.SelectedValue("IsActive");
                freeze.Text = active is bool b && b ? "Freeze Account" : "Activate Account";
            };
            _list.Menu = menu;
            _list.RowDoubleClicked += (s, e) => ShowDetails();
            Load += (s, e) => RefreshList();
        }

        private void RefreshList() => UI.Try(() => _list.SetData(clsUser.GetAll()));

        private void ShowDetails()
        {
            if (_list.SelectedID < 0) return;
            using (var f = new frmUserDetails(_list.SelectedID)) f.ShowDialog(this);
            RefreshList();
        }

        private void AddNew()
        {
            using (var f = new frmAddEditUser()) f.ShowDialog(this);
            RefreshList();
        }

        private void Edit()
        {
            if (_list.SelectedID < 0) return;
            using (var f = new frmAddEditUser(_list.SelectedID)) f.ShowDialog(this);
            RefreshList();
        }

        private void ToggleActive()
        {
            int id = _list.SelectedID;
            if (id < 0) return;
            if (id == clsGlobal.UserID) { UI.Warn("You cannot freeze your own account."); return; }
            clsUser u = clsUser.Find(id);
            if (u == null) return;
            if (!UI.Confirm($"{(u.IsActive ? "Freeze" : "Activate")} the account of '{u.UserName}'?")) return;
            u.IsActive = !u.IsActive;
            if (UI.Try(() => u.Save())) RefreshList();
        }

        private void Delete()
        {
            int id = _list.SelectedID;
            if (id < 0) return;
            if (id == clsGlobal.UserID) { UI.Warn("You cannot delete your own account."); return; }
            if (!UI.Confirm($"Are you sure you want to delete user [{id}]?")) return;
            if (UI.Try(() => clsUser.Delete(id))) { UI.Info("User deleted successfully."); RefreshList(); }
        }
    }

    internal class frmAddEditUser : Form
    {
        private readonly clsUser _user;
        private readonly bool _isNew;
        private readonly TabControl _tabs = new TabControl { Location = new Point(10, 55), Size = new Size(760, 400) };
        private readonly TabPage _tabPerson = new TabPage("1. Personal Info");
        private readonly TabPage _tabLogin = new TabPage("2. Login Info");
        private readonly ctrlPersonCardWithFilter _person = new ctrlPersonCardWithFilter { Location = new Point(10, 10) };
        private readonly Label _lblUserID;
        private readonly TextBox _userName, _password, _confirm;
        private readonly CheckBox _isActive;
        private readonly Dictionary<enPermissions, CheckBox> _perms = new Dictionary<enPermissions, CheckBox>();
        private readonly CheckBox _admin;
        private readonly Button _btnSave;

        public frmAddEditUser() : this(-1) { }

        public frmAddEditUser(int userID)
        {
            _isNew = userID <= 0;
            _user = _isNew ? new clsUser() : clsUser.Find(userID);

            UI.SetupDialog(this, _isNew ? "Add New User" : "Update User", 780, 510);
            UI.Title(this, _isNew ? "Add New User" : "Update User");

            _tabPerson.BackColor = _tabLogin.BackColor = UI.Back;
            _tabPerson.Controls.Add(_person);
            UI.Btn(_tabPerson, "Next >", 625, 330, (s, e) => GoToLogin(), 110, 32);
            _tabs.TabPages.Add(_tabPerson);
            _tabs.TabPages.Add(_tabLogin);
            _tabs.Selecting += (s, e) => { if (e.TabPage == _tabLogin && !CanGoToLogin()) e.Cancel = true; };
            Controls.Add(_tabs);

            var t = _tabLogin;
            _lblUserID = UI.Field(t, "User ID:", 30, 25, 140, 150);
            UI.Lbl(t, "User Name:", 30, 65);
            _userName = UI.Txt(t, 170, 65, 220, 20);
            UI.Lbl(t, _isNew ? "Password:" : "New Password:", 30, 105);
            _password = UI.Txt(t, 170, 105, 220, 50);
            _password.UseSystemPasswordChar = true;
            UI.Lbl(t, "Confirm Password:", 30, 145);
            _confirm = UI.Txt(t, 170, 145, 220, 50);
            _confirm.UseSystemPasswordChar = true;
            if (!_isNew) UI.Lbl(t, "(leave empty to keep the current password)", 400, 105).ForeColor = Color.Gray;
            _isActive = UI.Chk(t, "Is Active (unchecked = frozen account)", 170, 185);
            _isActive.Checked = true;

            GroupBox pg = UI.Grp(t, "Permissions", 420, 140, 310, 210);
            _admin = UI.Chk(pg, "Administrator (all permissions)", 15, 28);
            AddPerm(pg, enPermissions.ManagePeople, "Manage people", 58);
            AddPerm(pg, enPermissions.ManageUsers, "Manage users", 86);
            AddPerm(pg, enPermissions.Applications, "Applications && license services", 114);
            AddPerm(pg, enPermissions.LicensesAndDrivers, "Drivers, detain && inquiries", 142);
            AddPerm(pg, enPermissions.SystemSettings, "System settings && fees", 170);
            _admin.CheckedChanged += (s, e) => { foreach (var c in _perms.Values) { c.Enabled = !_admin.Checked; if (_admin.Checked) c.Checked = true; } };

            UI.Btn(this, "Close", 540, 465, (s, e) => Close(), 110, 36, false);
            _btnSave = UI.Btn(this, "Save", 660, 465, (s, e) => Save(), 110, 36);
            _btnSave.Enabled = !_isNew;

            Load += (s, e) => LoadData();
        }

        private void AddPerm(Control p, enPermissions perm, string text, int y) => _perms[perm] = UI.Chk(p, text, 35, y);

        private void LoadData()
        {
            if (_user == null) { UI.Error("User not found."); Close(); return; }
            if (_isNew) { _lblUserID.Text = "N/A"; _person.FocusSearch(); return; }

            _person.LoadPerson(_user.PersonID);
            _person.FilterEnabled = false;
            _lblUserID.Text = _user.UserID.ToString();
            _userName.Text = _user.UserName;
            _isActive.Checked = _user.IsActive;
            _admin.Checked = _user.Permissions == enPermissions.All;
            if (!_admin.Checked)
                foreach (var kv in _perms) kv.Value.Checked = (_user.Permissions & kv.Key) == kv.Key;
            if (_user.UserID == clsGlobal.UserID) { _isActive.Enabled = false; _admin.Enabled = false; foreach (var c in _perms.Values) c.Enabled = false; }
        }

        private bool CanGoToLogin()
        {
            if (!_isNew) return true;
            if (_person.PersonID <= 0) { UI.Warn("Please find and select a person first."); return false; }
            if (clsUser.FindByPersonID(_person.PersonID) != null) { UI.Warn("The selected person is already a user. Choose another person."); return false; }
            return true;
        }

        private void GoToLogin()
        {
            if (!CanGoToLogin()) return;
            _btnSave.Enabled = true;
            _tabs.SelectedTab = _tabLogin;
            _userName.Focus();
        }

        private void Save()
        {
            if (!CanGoToLogin()) return;
            if (_password.Text != _confirm.Text) { UI.Warn("Password confirmation does not match."); return; }
            if (_isNew && _password.Text == "") { UI.Warn("Please enter a password."); return; }

            bool ok = UI.Try(() =>
            {
                _user.PersonID = _person.PersonID;
                _user.UserName = _userName.Text;
                if (_password.Text != "") _user.SetPassword(_password.Text);
                _user.IsActive = _isActive.Checked;
                enPermissions perms = enPermissions.None;
                if (_admin.Checked) perms = enPermissions.All;
                else foreach (var kv in _perms) if (kv.Value.Checked) perms |= kv.Key;
                _user.Permissions = perms;
                if (!_user.Save()) throw new Exception("The user could not be saved.");
            });
            if (!ok) return;

            if (_user.UserID == clsGlobal.UserID) clsGlobal.CurrentUser = clsUser.Find(_user.UserID);
            UI.Info("Data saved successfully.");
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal class frmUserDetails : Form
    {
        public frmUserDetails(int userID)
        {
            UI.SetupDialog(this, "User Details", 740, 410);
            UI.Title(this, "User Details");
            var card = new ctrlPersonCard { Location = new Point(10, 55) };
            Controls.Add(card);
            GroupBox g = UI.Grp(this, "Login Information", 10, 295, 720, 65);
            Label id = UI.Field(g, "User ID:", 15, 28, 70, 120);
            Label name = UI.Field(g, "User Name:", 220, 28, 90, 150);
            Label active = UI.Field(g, "Is Active:", 480, 28, 80, 120);
            UI.Btn(this, "Close", 620, 368, (s, e) => Close(), 110, 32, false);

            Load += (s, e) =>
            {
                clsUser u = clsUser.Find(userID);
                if (u == null) { UI.Error("User not found."); Close(); return; }
                card.LoadPerson(u.PersonID);
                id.Text = u.UserID.ToString();
                name.Text = u.UserName;
                active.Text = UI.YesNo(u.IsActive);
            };
        }
    }

    internal class frmChangePassword : Form
    {
        public frmChangePassword(int userID)
        {
            UI.SetupDialog(this, "Change Password", 740, 520);
            UI.Title(this, "Change Password");
            var card = new ctrlPersonCard { Location = new Point(10, 55), AllowEdit = false };
            Controls.Add(card);

            GroupBox g = UI.Grp(this, "Password", 10, 295, 720, 170);
            bool needCurrent = userID == clsGlobal.UserID;
            UI.Lbl(g, "Current Password:", 20, 32);
            TextBox current = UI.Txt(g, 180, 32, 220, 50);
            current.UseSystemPasswordChar = true;
            current.Enabled = needCurrent;
            if (!needCurrent) UI.Lbl(g, "(not required for other users)", 410, 32).ForeColor = Color.Gray;
            UI.Lbl(g, "New Password:", 20, 72);
            TextBox pass = UI.Txt(g, 180, 72, 220, 50);
            pass.UseSystemPasswordChar = true;
            UI.Lbl(g, "Confirm Password:", 20, 112);
            TextBox confirm = UI.Txt(g, 180, 112, 220, 50);
            confirm.UseSystemPasswordChar = true;

            clsUser user = clsUser.Find(userID);
            UI.Btn(this, "Close", 500, 476, (s, e) => Close(), 110, 34, false);
            UI.Btn(this, "Save", 620, 476, (s, e) =>
            {
                if (needCurrent && !user.CheckPassword(current.Text)) { UI.Warn("The current password is wrong."); return; }
                if (pass.Text != confirm.Text) { UI.Warn("Password confirmation does not match."); return; }
                if (UI.Try(() => { user.SetPassword(pass.Text); user.Save(); }))
                {
                    if (needCurrent) { clsGlobal.CurrentUser = user; clsGlobal.ForgetCredentials(); }
                    UI.Info("Password changed successfully.");
                    Close();
                }
            }, 110, 34);

            Load += (s, e) =>
            {
                if (user == null) { UI.Error("User not found."); Close(); return; }
                card.LoadPerson(user.PersonID);
            };
        }
    }
}
