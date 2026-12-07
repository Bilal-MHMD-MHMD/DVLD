using System;
using System.Windows.Forms;
using DVLDSystem.Global;
using DVLDSystem.Settings;
using DVLDSystem_Business;

namespace DVLDSystem.Licenses
{
    internal class frmListDrivers : frmSimpleList
    {
        public frmListDrivers() : base("Drivers", clsDriver.GetAll, null, 1000, 560)
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("Show Person Info", null, (s, e) => With(pid => new People.frmPersonDetails(pid)));
            menu.Items.Add("Show License History", null, (s, e) => With(pid => new frmLicenseHistory(pid)));
            List.Menu = menu;
            List.RowDoubleClicked += (s, e) => With(pid => new frmLicenseHistory(pid));
        }

        private void With(Func<int, Form> make)
        {
            object pid = List.SelectedValue("PersonID");
            if (pid == null) return;
            using (Form f = make(Convert.ToInt32(pid))) f.ShowDialog(this);
            RefreshList();
        }
    }

    internal class frmListDetainedLicenses : frmSimpleList
    {
        public frmListDetainedLicenses() : base("Detained Licenses", clsDetainedLicense.GetAll, null, 1200, 600)
        {
            List.AddButton("Release", (s, e) => Open(new frmReleaseLicense()), 110);
            List.AddButton("Detain", (s, e) => Open(new frmDetainLicense()), 110);

            var menu = new ContextMenuStrip();
            menu.Items.Add("Show License Info", null, (s, e) => Open(new frmLicenseDetails(LicenseID)));
            menu.Items.Add("Show License History", null, (s, e) =>
            {
                clsLicense l = clsLicense.Find(LicenseID);
                if (l != null) Open(new frmLicenseHistory(l.Driver.PersonID));
            });
            var release = menu.Items.Add("Release Detained License", null, (s, e) => Open(new frmReleaseLicense(LicenseID)));
            menu.Opening += (s, e) =>
            {
                if (List.SelectedID < 0) { e.Cancel = true; return; }
                release.Enabled = !Convert.ToBoolean(List.SelectedValue("IsReleased"));
            };
            List.Menu = menu;
            Load += (s, e) => List.SetFilter("IsReleased", "No");
        }

        private int LicenseID => List.SelectedID < 0 ? -1 : Convert.ToInt32(List.SelectedValue("LicenseID"));

        private void Open(Form f)
        {
            using (f) f.ShowDialog(this);
            RefreshList();
        }
    }

    internal class frmListInternationalLicenses : frmSimpleList
    {
        public frmListInternationalLicenses() : base("International License Applications", clsInternationalLicense.GetAll, null, 1200, 600)
        {
            List.AddButton("+ New", (s, e) => Open(new frmNewInternationalLicense()), 110);
            var menu = new ContextMenuStrip();
            menu.Items.Add("Show International License", null, (s, e) => { if (List.SelectedID > 0) Open(new frmInternationalLicenseDetails(List.SelectedID)); });
            menu.Items.Add("Show License History", null, (s, e) =>
            {
                if (List.SelectedID < 0) return;
                clsInternationalLicense l = clsInternationalLicense.Find(List.SelectedID);
                Open(new frmLicenseHistory(l.Driver.PersonID));
            });
            List.Menu = menu;
            List.RowDoubleClicked += (s, e) => { if (List.SelectedID > 0) Open(new frmInternationalLicenseDetails(List.SelectedID)); };
        }

        private void Open(Form f)
        {
            using (f) f.ShowDialog(this);
            RefreshList();
        }
    }
}
