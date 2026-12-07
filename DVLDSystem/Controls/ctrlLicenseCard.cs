using System;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Global;
using DVLDSystem_Business;

namespace DVLDSystem.Controls
{
    /// <summary>Shows a local driving license like a license card.</summary>
    internal class ctrlLicenseCard : UserControl
    {
        private readonly Label _class, _name, _licenseID, _nationalNo, _gender, _issueDate, _issueReason, _notes,
                               _isActive, _dob, _driverID, _expDate, _isDetained;
        private readonly PictureBox _pic;

        public clsLicense License { get; private set; }
        public int LicenseID => License?.LicenseID ?? -1;

        public ctrlLicenseCard()
        {
            Size = new Size(720, 290);
            Font = UI.Normal;
            GroupBox g = UI.Grp(this, "Driver License Info", 0, 0, 720, 290);

            _class = UI.Field(g, "Class:", 15, 28, 110, 420);
            _name = UI.Field(g, "Name:", 15, 58, 110, 420);
            _licenseID = UI.Field(g, "License ID:", 15, 88, 110, 150);
            _nationalNo = UI.Field(g, "National No:", 15, 118, 110, 150);
            _gender = UI.Field(g, "Gender:", 15, 148, 110, 150);
            _issueDate = UI.Field(g, "Issue Date:", 15, 178, 110, 150);
            _issueReason = UI.Field(g, "Issue Reason:", 15, 208, 110, 170);
            _notes = UI.Field(g, "Notes:", 15, 238, 110, 430);

            _isActive = UI.Field(g, "Is Active:", 290, 88, 110, 140);
            _dob = UI.Field(g, "Date of Birth:", 290, 118, 110, 140);
            _driverID = UI.Field(g, "Driver ID:", 290, 148, 110, 140);
            _expDate = UI.Field(g, "Expiration:", 290, 178, 110, 140);
            _isDetained = UI.Field(g, "Is Detained:", 290, 208, 110, 140);

            _pic = UI.Pic(g, 570, 25, 130, 160);
        }

        public bool LoadLicense(int licenseID, bool showNotFound = true)
        {
            clsLicense l = clsLicense.Find(licenseID);
            if (l == null)
            {
                Reset();
                if (showNotFound) UI.Warn($"No license with ID {licenseID} was found.", "Not found");
                return false;
            }
            License = l;
            clsPerson p = l.Driver.Person;
            _class.Text = l.LicenseClass.ClassName;
            _name.Text = p.FullName;
            _licenseID.Text = l.LicenseID.ToString();
            _nationalNo.Text = p.NationalNo;
            _gender.Text = p.GenderText;
            _issueDate.Text = UI.Date(l.IssueDate);
            _issueReason.Text = l.IssueReasonText;
            _notes.Text = string.IsNullOrWhiteSpace(l.Notes) ? "No notes" : l.Notes;
            _isActive.Text = UI.YesNo(l.IsActive);
            _isActive.ForeColor = l.IsActive ? UI.Success : UI.Danger;
            _dob.Text = UI.Date(p.DateOfBirth);
            _driverID.Text = l.DriverID.ToString();
            _expDate.Text = UI.Date(l.ExpirationDate) + (l.IsExpired ? " (expired)" : "");
            _expDate.ForeColor = l.IsExpired ? UI.Danger : Color.Black;
            bool detained = l.IsDetained;
            _isDetained.Text = UI.YesNo(detained);
            _isDetained.ForeColor = detained ? UI.Danger : Color.Black;
            _pic.Image = UI.PersonImage(p.ImagePath, p.Gender);
            return true;
        }

        public void Reset()
        {
            License = null;
            foreach (var l in new[] { _class, _name, _licenseID, _nationalNo, _gender, _issueDate, _issueReason, _notes, _isActive, _dob, _driverID, _expDate, _isDetained })
            {
                l.Text = UI.Unknown;
                l.ForeColor = Color.Black;
            }
            _pic.Image = UI.DefaultPersonImage(0);
        }
    }

    /// <summary>License card with a "License ID" search box.</summary>
    internal class ctrlLicenseCardWithFilter : UserControl
    {
        private readonly GroupBox _filter;
        private readonly TextBox _txt;
        public readonly ctrlLicenseCard Card = new ctrlLicenseCard();

        public event EventHandler<int> LicenseSelected;

        public clsLicense License => Card.License;

        public ctrlLicenseCardWithFilter()
        {
            Size = new Size(720, 370);
            Font = UI.Normal;
            _filter = UI.Grp(this, "Find License", 0, 0, 720, 70);
            UI.Lbl(_filter, "License ID:", 15, 30);
            _txt = UI.Txt(_filter, 100, 28, 200, 10);
            _txt.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            _txt.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Find(); } };
            UI.Btn(_filter, "Search", 310, 24, (s, e) => Find(), 100, 32);

            Card.Location = new Point(0, 78);
            Controls.Add(Card);
            Card.Reset();
        }

        public bool FilterEnabled { get => _filter.Enabled; set => _filter.Enabled = value; }

        public void FocusSearch() => _txt.Focus();

        public void LoadLicense(int licenseID)
        {
            _txt.Text = licenseID.ToString();
            if (Card.LoadLicense(licenseID)) LicenseSelected?.Invoke(this, licenseID);
        }

        /// <summary>Reloads the currently shown license (e.g. after it was detained or replaced).</summary>
        public void Reload()
        {
            if (Card.License != null) Card.LoadLicense(Card.License.LicenseID, false);
        }

        private void Find()
        {
            if (!int.TryParse(_txt.Text.Trim(), out int id)) { UI.Warn("Please enter a license ID.", "Find License"); return; }
            if (Card.LoadLicense(id)) LicenseSelected?.Invoke(this, id);
        }
    }

    /// <summary>Basic information shared by every application type.</summary>
    internal class ctrlApplicationInfo : UserControl
    {
        private readonly Label _id, _status, _fees, _type, _applicant, _date, _statusDate, _createdBy;
        private readonly LinkLabel _lnkPerson;
        private int _personID = -1;

        public ctrlApplicationInfo()
        {
            Size = new Size(720, 160);
            Font = UI.Normal;
            GroupBox g = UI.Grp(this, "Application Basic Info", 0, 0, 720, 160);
            _id = UI.Field(g, "Application ID:", 15, 28, 120, 200);
            _status = UI.Field(g, "Status:", 15, 58, 120, 200);
            _fees = UI.Field(g, "Fees:", 15, 88, 120, 200);
            _type = UI.Field(g, "Type:", 15, 118, 120, 220);
            _applicant = UI.Field(g, "Applicant:", 360, 28, 110, 230);
            _date = UI.Field(g, "Date:", 360, 58, 110, 200);
            _statusDate = UI.Field(g, "Status Date:", 360, 88, 110, 200);
            _createdBy = UI.Field(g, "Created By:", 360, 118, 110, 200);
            _lnkPerson = UI.Link(g, "View Person Info", 590, 118, (s, e) =>
            {
                if (_personID > 0)
                    using (var f = new People.frmPersonDetails(_personID)) f.ShowDialog(FindForm());
            });
        }

        public void LoadApplication(int applicationID)
        {
            clsApplication a = clsApplication.Find(applicationID);
            if (a == null) { Reset(); return; }
            _personID = a.ApplicantPersonID;
            _id.Text = a.ApplicationID.ToString();
            _status.Text = a.StatusText;
            _fees.Text = UI.Money(a.PaidFees);
            _type.Text = a.ApplicationTypeInfo?.Title ?? UI.Unknown;
            _applicant.Text = a.ApplicantPerson?.FullName ?? UI.Unknown;
            _date.Text = UI.Date(a.ApplicationDate);
            _statusDate.Text = UI.Date(a.LastStatusDate);
            _createdBy.Text = a.CreatedByUser?.UserName ?? UI.Unknown;
        }

        public void Reset()
        {
            _personID = -1;
            foreach (var l in new[] { _id, _status, _fees, _type, _applicant, _date, _statusDate, _createdBy }) l.Text = UI.Unknown;
        }
    }

    /// <summary>Local driving license application info (class, passed tests) + basic application info.</summary>
    internal class ctrlLDLApplicationInfo : UserControl
    {
        private readonly Label _id, _class, _passed;
        private readonly LinkLabel _lnkLicense;
        private readonly ctrlApplicationInfo _appInfo = new ctrlApplicationInfo();
        private int _licenseID = -1;

        public clsLocalDrivingLicenseApplication LDLApp { get; private set; }

        public ctrlLDLApplicationInfo()
        {
            Size = new Size(720, 260);
            Font = UI.Normal;
            GroupBox g = UI.Grp(this, "Driving License Application Info", 0, 0, 720, 95);
            _id = UI.Field(g, "D.L. App ID:", 15, 28, 120, 120);
            _class = UI.Field(g, "Applied for:", 280, 28, 100, 320);
            _passed = UI.Field(g, "Passed Tests:", 15, 58, 120, 120);
            _lnkLicense = UI.Link(g, "Show License Info", 280, 58, (s, e) =>
            {
                if (_licenseID > 0) using (var f = new Licenses.frmLicenseDetails(_licenseID)) f.ShowDialog(FindForm());
            });
            _appInfo.Location = new Point(0, 100);
            Controls.Add(_appInfo);
        }

        public void LoadApplication(int ldlAppID)
        {
            LDLApp = clsLocalDrivingLicenseApplication.Find(ldlAppID);
            if (LDLApp == null) { UI.Warn($"Application {ldlAppID} was not found."); return; }
            _id.Text = LDLApp.LocalDrivingLicenseApplicationID.ToString();
            _class.Text = LDLApp.LicenseClass.ClassName;
            _passed.Text = LDLApp.PassedTestsCount + " / 3";
            _licenseID = LDLApp.GetIssuedLicenseID();
            _lnkLicense.Enabled = _licenseID > 0;
            _appInfo.LoadApplication(LDLApp.ApplicationID);
        }
    }
}
