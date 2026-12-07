using System;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Controls;
using DVLDSystem.Global;
using DVLDSystem_Business;

namespace DVLDSystem.Licenses
{
    internal class frmLicenseDetails : Form
    {
        public frmLicenseDetails(int licenseID)
        {
            UI.SetupDialog(this, "License Details", 740, 395);
            UI.Title(this, "Driver License Info");
            var card = new ctrlLicenseCard { Location = new Point(10, 50) };
            Controls.Add(card);
            UI.Btn(this, "Close", 620, 352, (s, e) => Close(), 110, 32, false);
            Load += (s, e) => card.LoadLicense(licenseID);
        }
    }

    /// <summary>License inquiry: all local and international licenses of a person (by National No, Person ID or License ID).</summary>
    internal class frmLicenseHistory : Form
    {
        private readonly ctrlPersonCardWithFilter _person = new ctrlPersonCardWithFilter { Location = new Point(10, 95) };
        private readonly ctrlDataList _local = new ctrlDataList { Dock = DockStyle.Fill };
        private readonly ctrlDataList _intl = new ctrlDataList { Dock = DockStyle.Fill };
        private readonly Label _lblDriver;

        public frmLicenseHistory() : this(-1) { }

        public frmLicenseHistory(int personID)
        {
            UI.SetupDialog(this, "License History", 740, 720);
            UI.Title(this, "License History / Inquiry");

            UI.Lbl(this, "Or find by License ID:", 15, 58);
            TextBox lic = UI.Txt(this, 175, 58, 120, 10);
            lic.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            UI.Btn(this, "Find", 305, 54, (s, e) =>
            {
                clsLicense l = int.TryParse(lic.Text, out int id) ? clsLicense.Find(id) : null;
                if (l == null) { UI.Warn("License not found."); return; }
                _person.LoadPerson(l.Driver.PersonID);
            }, 80, 30);
            _lblDriver = UI.Field(this, "Driver ID:", 450, 58, 80, 150);

            Controls.Add(_person);
            _person.Card.AllowEdit = false;
            _person.PersonSelected += (s, id) => LoadHistory(id);

            var tabs = new TabControl { Location = new Point(10, 415), Size = new Size(720, 255) };
            var t1 = new TabPage("Local Licenses"); t1.Controls.Add(_local);
            var t2 = new TabPage("International Licenses"); t2.Controls.Add(_intl);
            tabs.TabPages.Add(t1); tabs.TabPages.Add(t2);
            Controls.Add(tabs);

            var menu = new ContextMenuStrip();
            menu.Items.Add("Show License Info", null, (s, e) =>
            {
                if (_local.SelectedID > 0) using (var f = new frmLicenseDetails(_local.SelectedID)) f.ShowDialog(this);
            });
            _local.Menu = menu;
            _local.RowDoubleClicked += (s, e) => { if (_local.SelectedID > 0) using (var f = new frmLicenseDetails(_local.SelectedID)) f.ShowDialog(this); };
            _intl.RowDoubleClicked += (s, e) => { if (_intl.SelectedID > 0) using (var f = new frmInternationalLicenseDetails(_intl.SelectedID)) f.ShowDialog(this); };

            UI.Btn(this, "Close", 620, 678, (s, e) => Close(), 110, 34, false);
            Load += (s, e) => { if (personID > 0) { _person.LoadPerson(personID); _person.FilterEnabled = false; } else _person.FocusSearch(); };
        }

        private void LoadHistory(int personID)
        {
            UI.Try(() =>
            {
                clsDriver d = clsDriver.FindByPersonID(personID);
                _lblDriver.Text = d == null ? "Not a driver" : d.DriverID.ToString();
                if (d == null)
                {
                    _local.SetData(new System.Data.DataTable());
                    _intl.SetData(new System.Data.DataTable());
                    return;
                }
                _local.SetData(d.GetLocalLicenses());
                _intl.SetData(d.GetInternationalLicenses());
            });
        }
    }

    /// <summary>Base for service forms that start from a local license (renew, replace, detain, release, international).</summary>
    internal abstract class frmLicenseServiceBase : Form
    {
        protected readonly ctrlLicenseCardWithFilter Finder = new ctrlLicenseCardWithFilter { Location = new Point(10, 50) };
        protected readonly GroupBox AppGroup;
        protected readonly Button BtnAction;
        protected readonly LinkLabel LnkHistory, LnkNewLicense;
        protected int ResultLicenseID = -1;

        protected frmLicenseServiceBase(string title, string actionText, int appGroupHeight)
        {
            UI.SetupDialog(this, title, 740, 50 + 370 + appGroupHeight + 60);
            UI.Title(this, title);
            Controls.Add(Finder);
            AppGroup = UI.Grp(this, "Application", 10, 425, 720, appGroupHeight);

            int y = 425 + appGroupHeight + 14;
            LnkHistory = UI.Link(this, "Show License History", 15, y + 6, (s, e) =>
            {
                if (Finder.License != null) using (var f = new frmLicenseHistory(Finder.License.Driver.PersonID)) f.ShowDialog(this);
            });
            LnkNewLicense = UI.Link(this, "Show New License Info", 180, y + 6, (s, e) => ShowResult());
            LnkHistory.Enabled = LnkNewLicense.Enabled = false;
            UI.Btn(this, "Close", 470, y, (s, e) => Close(), 110, 36, false);
            BtnAction = UI.Btn(this, actionText, 590, y, (s, e) => DoAction(), 140, 36);
            BtnAction.Enabled = false;

            Finder.LicenseSelected += (s, id) =>
            {
                LnkHistory.Enabled = true;
                string problem = Check(Finder.License);
                BtnAction.Enabled = problem == null;
                OnLicenseLoaded(Finder.License);
                if (problem != null) UI.Warn(problem);
            };
            Load += (s, e) => Finder.FocusSearch();
        }

        /// <summary>Return null when the service can be done for this license, otherwise the reason.</summary>
        protected abstract string Check(clsLicense license);
        protected virtual void OnLicenseLoaded(clsLicense license) { }
        protected abstract void DoAction();

        protected virtual void ShowResult()
        {
            if (ResultLicenseID > 0) using (var f = new frmLicenseDetails(ResultLicenseID)) f.ShowDialog(this);
        }

        protected void Done(string message)
        {
            BtnAction.Enabled = false;
            Finder.FilterEnabled = false;
            LnkNewLicense.Enabled = ResultLicenseID > 0;
            Finder.Reload();
            UI.Info(message);
        }
    }

    internal class frmRenewLicense : frmLicenseServiceBase
    {
        private readonly Label _appFees, _visionFees, _licenseFees, _total, _oldID, _newID, _expDate;
        private readonly CheckBox _vision;
        private readonly TextBox _notes;

        public frmRenewLicense() : base("Renew Driving License", "Renew", 175)
        {
            var g = AppGroup;
            _appFees = UI.Field(g, "Application Fees:", 15, 25, 130, 100);
            _visionFees = UI.Field(g, "Vision Test Fees:", 15, 52, 130, 100);
            _licenseFees = UI.Field(g, "License Fees:", 15, 79, 130, 100);
            _total = UI.Field(g, "Total Fees:", 15, 106, 130, 100);
            _oldID = UI.Field(g, "Old License ID:", 260, 25, 120, 80);
            _newID = UI.Field(g, "Renewed Lic. ID:", 260, 52, 120, 80);
            _expDate = UI.Field(g, "New Expiration:", 260, 79, 120, 100);
            UI.Field(g, "Created By:", 260, 106, 120, 100).Text = clsGlobal.CurrentUser.UserName;
            _vision = UI.Chk(g, "Vision test passed (fees paid)", 15, 140);
            UI.Lbl(g, "Notes:", 480, 25);
            _notes = UI.Txt(g, 480, 50, 225, 500, true, 110);
        }

        protected override string Check(clsLicense l)
        {
            if (!l.IsActive) return "This license is not active. Use the driver's current license.";
            if (l.IsDetained) return "This license is detained. Release it first.";
            if (!l.IsExpired) return $"This license is not expired yet. It expires on {UI.Date(l.ExpirationDate)}.";
            return null;
        }

        protected override void OnLicenseLoaded(clsLicense l)
        {
            decimal app = clsApplicationType.FeesOf(enApplicationType.RenewLicense);
            decimal vision = clsTestType.Find(enTestType.Vision).Fees;
            _appFees.Text = UI.Money(app);
            _visionFees.Text = UI.Money(vision);
            _licenseFees.Text = UI.Money(l.LicenseClass.ClassFees);
            _total.Text = UI.Money(app + vision + l.LicenseClass.ClassFees);
            _oldID.Text = l.LicenseID.ToString();
            _expDate.Text = UI.Date(DateTime.Now.AddYears(l.LicenseClass.DefaultValidityLength));
            _notes.Text = l.Notes;
        }

        protected override void DoAction()
        {
            if (!UI.Confirm("Renew this license?")) return;
            clsLicense n = null;
            if (!UI.Try(() => n = Finder.License.Renew(_vision.Checked, _notes.Text.Trim(), clsGlobal.UserID))) return;
            ResultLicenseID = n.LicenseID;
            _newID.Text = n.LicenseID.ToString();
            Done($"License renewed successfully. New License ID = {n.LicenseID}.");
        }
    }

    internal class frmReplaceLicense : frmLicenseServiceBase
    {
        private readonly RadioButton _damaged, _lost;
        private readonly Label _fees, _oldID, _newID;

        public frmReplaceLicense() : base("Replacement for Damaged / Lost License", "Issue Replacement", 120)
        {
            var g = AppGroup;
            _damaged = new RadioButton { Text = "Damaged license", Location = new Point(15, 28), AutoSize = true, Checked = true, Font = UI.Normal, ForeColor = Color.Black };
            _lost = new RadioButton { Text = "Lost license", Location = new Point(180, 28), AutoSize = true, Font = UI.Normal, ForeColor = Color.Black };
            g.Controls.Add(_damaged); g.Controls.Add(_lost);
            _fees = UI.Field(g, "Application Fees:", 15, 60, 130, 100);
            UI.Field(g, "Created By:", 15, 88, 130, 150).Text = clsGlobal.CurrentUser.UserName;
            _oldID = UI.Field(g, "Old License ID:", 380, 60, 130, 100);
            _newID = UI.Field(g, "Replaced Lic. ID:", 380, 88, 130, 100);
            EventHandler upd = (s, e) => _fees.Text = UI.Money(clsApplicationType.FeesOf(
                _lost.Checked ? enApplicationType.ReplaceLostLicense : enApplicationType.ReplaceDamagedLicense));
            _damaged.CheckedChanged += upd;
            upd(null, null);
        }

        protected override string Check(clsLicense l)
        {
            if (!l.IsActive) return "This license is not active. Use the driver's current license.";
            if (l.IsDetained) return "This license is detained. Release it first.";
            if (l.IsExpired) return "This license is expired. Use the renew service instead.";
            return null;
        }

        protected override void OnLicenseLoaded(clsLicense l) => _oldID.Text = l.LicenseID.ToString();

        protected override void DoAction()
        {
            if (!UI.Confirm("Issue a replacement license? The old license will be deactivated.")) return;
            clsLicense n = null;
            var reason = _lost.Checked ? enIssueReason.ReplaceLost : enIssueReason.ReplaceDamaged;
            if (!UI.Try(() => n = Finder.License.Replace(reason, clsGlobal.UserID))) return;
            ResultLicenseID = n.LicenseID;
            _newID.Text = n.LicenseID.ToString();
            _damaged.Enabled = _lost.Enabled = false;
            Done($"Replacement license issued successfully. New License ID = {n.LicenseID}.");
        }
    }

    internal class frmDetainLicense : frmLicenseServiceBase
    {
        private readonly NumericUpDown _fine;
        private readonly TextBox _reason;
        private readonly Label _detainID;

        public frmDetainLicense() : base("Detain License", "Detain", 140)
        {
            var g = AppGroup;
            g.Text = "Detain Info";
            _detainID = UI.Field(g, "Detain ID:", 15, 28, 110, 100);
            UI.Field(g, "Detain Date:", 15, 58, 110, 120).Text = UI.Date(DateTime.Now);
            UI.Field(g, "Created By:", 15, 88, 110, 120).Text = clsGlobal.CurrentUser.UserName;
            UI.Lbl(g, "Fine Fees ($):", 270, 28);
            _fine = UI.Num(g, 380, 28, 120, 0, 100000, 2);
            UI.Lbl(g, "Reason:", 270, 62);
            _reason = UI.Txt(g, 380, 60, 320, 500, true, 65);
            LnkNewLicense.Visible = false;
        }

        protected override string Check(clsLicense l)
        {
            if (!l.IsActive) return "This license is not active.";
            if (l.IsDetained) return "This license is already detained.";
            return null;
        }

        protected override void DoAction()
        {
            if (!UI.Confirm("Detain this license?")) return;
            clsDetainedLicense d = null;
            if (!UI.Try(() => d = Finder.License.Detain(_fine.Value, _reason.Text, clsGlobal.UserID))) return;
            _detainID.Text = d.DetainID.ToString();
            Done($"License detained successfully. Detain ID = {d.DetainID}.");
        }
    }

    internal class frmReleaseLicense : frmLicenseServiceBase
    {
        private readonly Label _detainID, _detainDate, _fine, _appFees, _total, _appID, _reason;
        private readonly int _initialLicenseID;

        public frmReleaseLicense() : this(-1) { }

        public frmReleaseLicense(int licenseID) : base("Release Detained License", "Release", 140)
        {
            _initialLicenseID = licenseID;
            var g = AppGroup;
            g.Text = "Detain Info";
            _detainID = UI.Field(g, "Detain ID:", 15, 25, 130, 100);
            _detainDate = UI.Field(g, "Detain Date:", 15, 52, 130, 120);
            _reason = UI.Field(g, "Reason:", 15, 79, 130, 520);
            _appID = UI.Field(g, "Release App ID:", 15, 106, 130, 100);
            _fine = UI.Field(g, "Fine Fees:", 400, 25, 130, 120);
            _appFees = UI.Field(g, "Application Fees:", 400, 52, 130, 120);
            _total = UI.Field(g, "Total Fees:", 400, 106, 130, 120);
            LnkNewLicense.Visible = false;
            if (licenseID > 0) Load += (s, e) => Finder.LoadLicense(_initialLicenseID);
        }

        protected override string Check(clsLicense l) => l.IsDetained ? null : "This license is not detained.";

        protected override void OnLicenseLoaded(clsLicense l)
        {
            clsDetainedLicense d = l.ActiveDetain;
            if (d == null) return;
            decimal appFees = clsApplicationType.FeesOf(enApplicationType.ReleaseDetainedLicense);
            _detainID.Text = d.DetainID.ToString();
            _detainDate.Text = UI.Date(d.DetainDate);
            _reason.Text = d.DetainReason;
            _fine.Text = UI.Money(d.FineFees);
            _appFees.Text = UI.Money(appFees);
            _total.Text = UI.Money(appFees + d.FineFees);
        }

        protected override void DoAction()
        {
            if (!UI.Confirm("The applicant pays the total fees and the license is handed back. Continue?")) return;
            clsDetainedLicense d = null;
            if (!UI.Try(() => d = Finder.License.Release(clsGlobal.UserID))) return;
            _appID.Text = d.ReleaseApplicationID?.ToString();
            Done("License released successfully.");
        }
    }

    internal class frmNewInternationalLicense : frmLicenseServiceBase
    {
        private readonly Label _intlID, _localID, _expDate;

        public frmNewInternationalLicense() : base("New International License", "Issue", 120)
        {
            var g = AppGroup;
            UI.Field(g, "Application Fees:", 15, 28, 130, 120).Text = UI.Money(clsApplicationType.FeesOf(enApplicationType.NewInternationalLicense));
            UI.Field(g, "Issue Date:", 15, 58, 130, 120).Text = UI.Date(DateTime.Now);
            _expDate = UI.Field(g, "Expiration Date:", 15, 88, 130, 120);
            _localID = UI.Field(g, "Local License ID:", 380, 28, 140, 100);
            _intlID = UI.Field(g, "Int. License ID:", 380, 58, 140, 100);
            UI.Field(g, "Created By:", 380, 88, 140, 150).Text = clsGlobal.CurrentUser.UserName;
            LnkNewLicense.Text = "Show International License";
        }

        protected override string Check(clsLicense l)
        {
            if (l.LicenseClassID != clsLicenseClass.OrdinaryDrivingLicenseClassID) return "International licenses are only issued for Class 3 (ordinary driving) licenses.";
            if (!l.IsActive) return "This license is not active.";
            if (l.IsExpired) return "This license is expired.";
            if (l.IsDetained) return "This license is detained.";
            return null;
        }

        protected override void OnLicenseLoaded(clsLicense l)
        {
            _localID.Text = l.LicenseID.ToString();
            _expDate.Text = UI.Date(DateTime.Now.AddYears(clsSettings.InternationalLicenseValidityYears));
        }

        protected override void DoAction()
        {
            clsInternationalLicense current = clsInternationalLicense.FindActiveForDriver(Finder.License.DriverID);
            string msg = current != null
                ? $"This driver already has an active international license (ID {current.InternationalLicenseID}). It will be cancelled and a new one issued. Continue?"
                : "Issue an international license?";
            if (!UI.Confirm(msg)) return;
            clsInternationalLicense n = null;
            if (!UI.Try(() => n = clsInternationalLicense.IssueNew(Finder.License.LicenseID, clsGlobal.UserID))) return;
            ResultLicenseID = n.InternationalLicenseID;
            _intlID.Text = n.InternationalLicenseID.ToString();
            Done($"International license issued successfully. ID = {n.InternationalLicenseID}.");
        }

        protected override void ShowResult()
        {
            if (ResultLicenseID > 0) using (var f = new frmInternationalLicenseDetails(ResultLicenseID)) f.ShowDialog(this);
        }
    }

    internal class frmInternationalLicenseDetails : Form
    {
        public frmInternationalLicenseDetails(int id)
        {
            UI.SetupDialog(this, "International License", 740, 330);
            UI.Title(this, "International Driver License");
            GroupBox g = UI.Grp(this, "International License Info", 10, 50, 720, 225);
            Label name = UI.Field(g, "Name:", 15, 28, 120, 420);
            Label intID = UI.Field(g, "Int. License ID:", 15, 58, 120, 150);
            Label localID = UI.Field(g, "Local License ID:", 15, 88, 120, 150);
            Label nat = UI.Field(g, "National No:", 15, 118, 120, 150);
            Label gender = UI.Field(g, "Gender:", 15, 148, 120, 150);
            Label issue = UI.Field(g, "Issue Date:", 15, 178, 120, 150);
            Label appID = UI.Field(g, "Application ID:", 290, 58, 120, 140);
            Label active = UI.Field(g, "Is Active:", 290, 88, 120, 140);
            Label dob = UI.Field(g, "Date of Birth:", 290, 118, 120, 140);
            Label driver = UI.Field(g, "Driver ID:", 290, 148, 120, 140);
            Label exp = UI.Field(g, "Expiration:", 290, 178, 120, 140);
            PictureBox pic = UI.Pic(g, 570, 25, 130, 160);
            UI.Btn(this, "Close", 620, 288, (s, e) => Close(), 110, 32, false);

            Load += (s, e) =>
            {
                clsInternationalLicense l = clsInternationalLicense.Find(id);
                if (l == null) { UI.Error("License not found."); Close(); return; }
                clsPerson p = l.Driver.Person;
                name.Text = p.FullName; intID.Text = l.InternationalLicenseID.ToString();
                localID.Text = l.IssuedUsingLocalLicenseID.ToString(); nat.Text = p.NationalNo; gender.Text = p.GenderText;
                issue.Text = UI.Date(l.IssueDate); appID.Text = l.ApplicationID.ToString(); active.Text = UI.YesNo(l.IsActive);
                dob.Text = UI.Date(p.DateOfBirth); driver.Text = l.DriverID.ToString();
                exp.Text = UI.Date(l.ExpirationDate) + (l.IsExpired ? " (expired)" : "");
                pic.Image = UI.PersonImage(p.ImagePath, p.Gender);
            };
        }
    }
}
