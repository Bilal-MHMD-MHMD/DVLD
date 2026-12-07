using System;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Applications;
using DVLDSystem.Global;
using DVLDSystem.Licenses;
using DVLDSystem.People;
using DVLDSystem.Settings;
using DVLDSystem.Users;
using DVLDSystem_Business;

namespace DVLDSystem
{
    internal class frmMain : Form
    {
        public bool SignedOut { get; private set; }

        private readonly ToolStripStatusLabel _status = new ToolStripStatusLabel();

        public frmMain()
        {
            Text = "DVLD - Driving & Vehicle License Department";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1000, 650);
            StartPosition = FormStartPosition.CenterScreen;
            Font = UI.Normal;
            BackColor = UI.Back;
            IsMdiContainer = false;

            var menu = new MenuStrip { BackColor = UI.Primary, ForeColor = Color.White, Font = new Font("Segoe UI", 11f), Padding = new Padding(8, 6, 0, 6) };
            MainMenuStrip = menu;

            // Applications
            var apps = TopMenu(menu, "Applications", enPermissions.Applications);
            var services = Sub(apps, "Driving Licenses Services");
            Sub(services, "New Local Driving License", () => new frmAddEditLDLApplication());
            Sub(services, "New International License", () => new frmNewInternationalLicense());
            services.DropDownItems.Add(new ToolStripSeparator());
            Sub(services, "Renew Driving License", () => new frmRenewLicense());
            Sub(services, "Replacement for Lost or Damaged License", () => new frmReplaceLicense());
            Sub(services, "Release Detained Driving License", () => new frmReleaseLicense());
            Sub(services, "Retake Test", () => new frmRetakeTest());
            var manageApps = Sub(apps, "Manage Applications");
            Sub(manageApps, "Local Driving License Applications", () => new frmListLDLApplications());
            Sub(manageApps, "International License Applications", () => new frmListInternationalLicenses());
            Sub(manageApps, "All Applications", () => new frmListAllApplications());
            apps.DropDownItems.Add(new ToolStripSeparator());
            var detain = Sub(apps, "Detain Licenses", null, enPermissions.LicensesAndDrivers);
            Sub(detain, "Manage Detained Licenses", () => new frmListDetainedLicenses());
            Sub(detain, "Detain License", () => new frmDetainLicense());
            Sub(detain, "Release Detained License", () => new frmReleaseLicense());
            apps.DropDownItems.Add(new ToolStripSeparator());
            Sub(apps, "Manage Application Types", () => new frmSimpleList("Application Types", clsApplicationType.GetAll, id => new frmEditApplicationType(id), 800, 450), enPermissions.SystemSettings);
            Sub(apps, "Manage Test Types", () => new frmSimpleList("Test Types", clsTestType.GetAll, id => new frmEditTestType(id), 950, 400), enPermissions.SystemSettings);
            Sub(apps, "Manage License Classes", () => new frmSimpleList("License Classes", clsLicenseClass.GetAll, id => new frmEditLicenseClass(id), 1150, 450), enPermissions.SystemSettings);

            TopMenu(menu, "People", enPermissions.ManagePeople, () => new frmListPeople());
            TopMenu(menu, "Drivers", enPermissions.LicensesAndDrivers, () => new frmListDrivers());
            TopMenu(menu, "License Inquiry", enPermissions.LicensesAndDrivers, () => new frmLicenseHistory());
            TopMenu(menu, "Users", enPermissions.ManageUsers, () => new frmListUsers());
            TopMenu(menu, "Settings", enPermissions.SystemSettings, () => new frmSystemSettings());

            var account = TopMenu(menu, "Account Settings", enPermissions.None);
            Sub(account, "Current User Info", () => new frmUserDetails(clsGlobal.UserID), enPermissions.None);
            Sub(account, "Change Password", () => new frmChangePassword(clsGlobal.UserID), enPermissions.None);
            account.DropDownItems.Add(new ToolStripSeparator());
            var signOut = new ToolStripMenuItem("Sign Out");
            signOut.Click += (s, e) => { SignedOut = true; Close(); };
            account.DropDownItems.Add(signOut);

            // Welcome area
            var welcome = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = UI.Primary, UseMnemonic = false,
                Font = new Font("Segoe UI", 26f, FontStyle.Bold),
                Text = "Driving & Vehicle License Department\n\nإدارة ترخيص السواقين والمركبات"
            };
            Controls.Add(welcome);

            var strip = new StatusStrip { BackColor = Color.White };
            strip.Items.Add(_status);
            Controls.Add(strip);
            Controls.Add(menu);

            Load += (s, e) => _status.Text = $"Logged in as: {clsGlobal.CurrentUser.UserName}  ({clsGlobal.CurrentUser.Person?.FullName})     {DateTime.Now:dddd, dd MMM yyyy}";
        }

        private ToolStripMenuItem TopMenu(MenuStrip menu, string text, enPermissions perm, Func<Form> open = null)
        {
            var item = new ToolStripMenuItem(text) { ForeColor = Color.White };
            if (open != null) item.Click += (s, e) => Open(open);
            item.Visible = perm == enPermissions.None || clsGlobal.Can(perm);
            menu.Items.Add(item);
            return item;
        }

        private ToolStripMenuItem Sub(ToolStripMenuItem parent, string text, Func<Form> open = null, enPermissions perm = enPermissions.None)
        {
            var item = new ToolStripMenuItem(text);
            if (open != null) item.Click += (s, e) => Open(open);
            if (perm != enPermissions.None) item.Visible = clsGlobal.Can(perm);
            parent.DropDownItems.Add(item);
            return item;
        }

        private void Open(Func<Form> make)
        {
            Form f = null;
            if (!UI.Try(() => f = make())) return;
            using (f) f.ShowDialog(this);
        }
    }
}
