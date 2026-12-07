using System;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Controls;
using DVLDSystem.Global;
using DVLDSystem.Licenses;
using DVLDSystem_Business;

namespace DVLDSystem.Applications
{
    internal class frmListLDLApplications : Form
    {
        private readonly ctrlDataList _list = new ctrlDataList { Dock = DockStyle.Fill };

        public frmListLDLApplications()
        {
            Text = "Local Driving License Applications";
            Size = new Size(1150, 620);
            StartPosition = FormStartPosition.CenterParent;
            Font = UI.Normal;
            BackColor = UI.Back;
            Controls.Add(_list);
            UI.Header(this, "Local Driving License Applications");

            _list.AddButton("+ New Application", (s, e) => AddNew(), 160);

            var menu = new ContextMenuStrip();
            var show = menu.Items.Add("Show Application Details", null, (s, e) => Open(new frmLDLApplicationDetails(_list.SelectedID)));
            menu.Items.Add(new ToolStripSeparator());
            var edit = menu.Items.Add("Edit Application", null, (s, e) => Open(new frmAddEditLDLApplication(_list.SelectedID)));
            var delete = menu.Items.Add("Delete Application", null, (s, e) => Delete());
            var cancel = menu.Items.Add("Cancel Application", null, (s, e) => Cancel());
            menu.Items.Add(new ToolStripSeparator());
            var tests = new ToolStripMenuItem("Schedule Tests");
            var vision = tests.DropDownItems.Add("Vision Test", null, (s, e) => Open(new frmTestAppointments(_list.SelectedID, enTestType.Vision)));
            var written = tests.DropDownItems.Add("Written Test", null, (s, e) => Open(new frmTestAppointments(_list.SelectedID, enTestType.Written)));
            var street = tests.DropDownItems.Add("Street Test", null, (s, e) => Open(new frmTestAppointments(_list.SelectedID, enTestType.Street)));
            menu.Items.Add(tests);
            var issue = menu.Items.Add("Issue Driving License (First Time)", null, (s, e) => Open(new frmIssueLicenseFirstTime(_list.SelectedID)));
            var showLicense = menu.Items.Add("Show License", null, (s, e) =>
            {
                int licID = clsLocalDrivingLicenseApplication.Find(_list.SelectedID)?.GetIssuedLicenseID() ?? -1;
                if (licID > 0) Open(new frmLicenseDetails(licID));
            });
            menu.Items.Add("Show Person License History", null, (s, e) =>
            {
                var app = clsLocalDrivingLicenseApplication.Find(_list.SelectedID);
                if (app != null) Open(new frmLicenseHistory(app.Person.PersonID));
            });

            menu.Opening += (s, e) =>
            {
                if (_list.SelectedID < 0) { e.Cancel = true; return; }
                string status = Convert.ToString(_list.SelectedValue("Status"));
                int passed = Convert.ToInt32(_list.SelectedValue("PassedTests"));
                bool isNew = status == "New";
                edit.Enabled = isNew && passed == 0;
                delete.Enabled = status != "Completed";
                cancel.Enabled = isNew;
                tests.Enabled = isNew && passed < 3;
                vision.Enabled = passed == 0;
                written.Enabled = passed == 1;
                street.Enabled = passed == 2;
                issue.Enabled = isNew && passed == 3;
                showLicense.Enabled = status == "Completed";
            };
            _list.Menu = menu;
            _list.RowDoubleClicked += (s, e) => Open(new frmLDLApplicationDetails(_list.SelectedID));
            Load += (s, e) => RefreshList();
        }

        private void RefreshList() => UI.Try(() => _list.SetData(clsLocalDrivingLicenseApplication.GetAll()));

        private void Open(Form f)
        {
            using (f) f.ShowDialog(this);
            RefreshList();
        }

        private void AddNew() => Open(new frmAddEditLDLApplication());

        private void Delete()
        {
            var app = clsLocalDrivingLicenseApplication.Find(_list.SelectedID);
            if (app == null || !UI.Confirm($"Delete application {app.LocalDrivingLicenseApplicationID}? This cannot be undone.")) return;
            if (UI.Try(() => app.Delete())) { UI.Info("Application deleted."); RefreshList(); }
        }

        private void Cancel()
        {
            var app = clsLocalDrivingLicenseApplication.Find(_list.SelectedID);
            if (app == null || !UI.Confirm($"Cancel application {app.LocalDrivingLicenseApplicationID}?")) return;
            if (UI.Try(() => app.Cancel())) { UI.Info("Application cancelled."); RefreshList(); }
        }
    }

    internal class frmAddEditLDLApplication : Form
    {
        private readonly clsLocalDrivingLicenseApplication _app;
        private readonly ctrlPersonCardWithFilter _person = new ctrlPersonCardWithFilter { Location = new Point(10, 55) };
        private readonly ComboBox _class;
        private readonly Label _lblID, _lblFees;

        public frmAddEditLDLApplication() : this(-1) { }

        public frmAddEditLDLApplication(int ldlAppID)
        {
            bool isNew = ldlAppID <= 0;
            _app = isNew ? null : clsLocalDrivingLicenseApplication.Find(ldlAppID);
            string title = isNew ? "New Local Driving License Application" : "Update Local Driving License Application";
            UI.SetupDialog(this, title, 740, 570);
            UI.Title(this, title);
            Controls.Add(_person);

            GroupBox g = UI.Grp(this, "Application", 10, 375, 720, 135);
            _lblID = UI.Field(g, "D.L. App ID:", 15, 28, 120, 150);
            UI.Field(g, "Application Date:", 15, 58, 120, 150).Text = UI.Date(isNew ? DateTime.Now : _app.Application.ApplicationDate);
            _lblFees = UI.Field(g, "Application Fees:", 15, 88, 120, 150);
            UI.Lbl(g, "License Class:", 320, 28);
            _class = UI.Cbo(g, 430, 28, 270);
            UI.Field(g, "Created By:", 320, 58, 110, 200).Text = isNew ? clsGlobal.CurrentUser.UserName : _app.Application.CreatedByUser?.UserName;

            UI.Btn(this, "Close", 500, 522, (s, e) => Close(), 110, 36, false);
            UI.Btn(this, "Save", 620, 522, (s, e) => Save(), 110, 36);

            Load += (s, e) =>
            {
                if (!isNew && _app == null) { UI.Error("Application not found."); Close(); return; }
                _class.DisplayMember = "ClassName";
                _class.ValueMember = "ID";
                _class.DataSource = clsLicenseClass.GetAll();
                _class.SelectedValue = isNew ? clsLicenseClass.OrdinaryDrivingLicenseClassID : _app.LicenseClassID;
                _lblFees.Text = UI.Money(isNew ? clsApplicationType.FeesOf(enApplicationType.NewLocalLicense) : _app.Application.PaidFees);
                if (isNew) { _lblID.Text = "N/A"; _person.FocusSearch(); }
                else
                {
                    _lblID.Text = _app.LocalDrivingLicenseApplicationID.ToString();
                    _person.LoadPerson(_app.Person.PersonID);
                    _person.FilterEnabled = false;
                }
            };
        }

        private void Save()
        {
            if (_person.PersonID <= 0) { UI.Warn("Please find and select the applicant first."); return; }
            int classID = Convert.ToInt32(_class.SelectedValue);
            clsLocalDrivingLicenseApplication saved = _app;
            bool ok = UI.Try(() =>
            {
                if (_app == null) saved = clsLocalDrivingLicenseApplication.CreateNew(_person.PersonID, classID, clsGlobal.UserID);
                else _app.ChangeLicenseClass(classID);
            });
            if (!ok) return;
            UI.Info($"Application saved successfully. D.L. App ID = {saved.LocalDrivingLicenseApplicationID}.\n\nNext step: schedule the vision test.");
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    internal class frmLDLApplicationDetails : Form
    {
        public frmLDLApplicationDetails(int ldlAppID)
        {
            UI.SetupDialog(this, "Local Driving License Application Details", 740, 355);
            UI.Title(this, "Application Details");
            var info = new ctrlLDLApplicationInfo { Location = new Point(10, 50) };
            Controls.Add(info);
            UI.Btn(this, "Close", 620, 315, (s, e) => Close(), 110, 32, false);
            Load += (s, e) => info.LoadApplication(ldlAppID);
        }
    }

    internal class frmTestAppointments : Form
    {
        private readonly int _ldlAppID;
        private readonly enTestType _testType;
        private readonly ctrlLDLApplicationInfo _info = new ctrlLDLApplicationInfo { Location = new Point(10, 50) };
        private readonly ctrlDataList _list = new ctrlDataList { Location = new Point(10, 320), Size = new Size(720, 210) };

        public frmTestAppointments(int ldlAppID, enTestType testType)
        {
            _ldlAppID = ldlAppID;
            _testType = testType;
            string title = clsTestType.Find(testType)?.Title + " Appointments";
            UI.SetupDialog(this, title, 740, 585);
            UI.Title(this, title);
            Controls.Add(_info);
            Controls.Add(_list);
            _list.AddButton("+ New Appointment", (s, e) => AddAppointment(), 170);

            var menu = new ContextMenuStrip();
            var editItem = menu.Items.Add("Change Date", null, (s, e) => Open(new frmScheduleTest(_ldlAppID, _testType, _list.SelectedID)));
            var takeItem = menu.Items.Add("Take Test", null, (s, e) => Open(new frmTakeTest(_list.SelectedID)));
            menu.Opening += (s, e) =>
            {
                if (_list.SelectedID < 0) { e.Cancel = true; return; }
                bool locked = Convert.ToBoolean(_list.SelectedValue("IsLocked"));
                editItem.Enabled = takeItem.Enabled = !locked;
            };
            _list.Menu = menu;

            UI.Btn(this, "Close", 620, 540, (s, e) => Close(), 110, 34, false);
            Load += (s, e) => RefreshData();
        }

        private void RefreshData()
        {
            UI.Try(() =>
            {
                _info.LoadApplication(_ldlAppID);
                if (_info.LDLApp != null) _list.SetData(_info.LDLApp.GetAppointments(_testType));
            });
        }

        private void Open(Form f)
        {
            using (f) f.ShowDialog(this);
            RefreshData();
        }

        private void AddAppointment()
        {
            var app = clsLocalDrivingLicenseApplication.Find(_ldlAppID);
            string reason = app?.CannotScheduleReason(_testType);
            if (reason != null) { UI.Warn(reason); return; }
            Open(new frmScheduleTest(_ldlAppID, _testType));
        }
    }

    /// <summary>Schedules a new appointment (or changes the date of an existing unlocked one).</summary>
    internal class frmScheduleTest : Form
    {
        public frmScheduleTest(int ldlAppID, enTestType testType, int appointmentID = -1)
        {
            var app = clsLocalDrivingLicenseApplication.Find(ldlAppID);
            clsTestAppointment appt = appointmentID > 0 ? clsTestAppointment.Find(appointmentID) : null;
            bool isNew = appt == null;
            clsTestType type = clsTestType.Find(testType);

            UI.SetupDialog(this, "Schedule Test", 520, 470);
            UI.Title(this, (isNew ? "Schedule " : "Reschedule ") + type.Title);

            GroupBox g = UI.Grp(this, type.Title, 10, 55, 500, 245);
            UI.Field(g, "D.L. App ID:", 15, 28, 130, 330).Text = app.LocalDrivingLicenseApplicationID.ToString();
            UI.Field(g, "License Class:", 15, 58, 130, 330).Text = app.LicenseClass.ClassName;
            UI.Field(g, "Applicant:", 15, 88, 130, 330).Text = app.Person.FullName;
            int trials = app.TrialsCount(testType);
            UI.Field(g, "Trials:", 15, 118, 130, 330).Text = trials.ToString();
            UI.Lbl(g, "Date:", 15, 150);
            DateTimePicker date = UI.Dtp(g, 145, 150, 250, true);
            date.MinDate = DateTime.Today;
            date.Value = isNew ? DateTime.Today.AddDays(1).AddHours(9) : (appt.AppointmentDate < DateTime.Today ? DateTime.Today : appt.AppointmentDate);

            decimal testFees, retakeFees;
            if (isNew) testFees = app.GetScheduleFees(testType, out retakeFees);
            else { testFees = appt.PaidFees; retakeFees = appt.RetakeFees; }
            UI.Field(g, "Test Fees:", 15, 185, 130, 150).Text = UI.Money(testFees);

            GroupBox r = UI.Grp(this, "Retake Test", 10, 305, 500, 95);
            UI.Field(r, "Retake App Fees:", 15, 28, 130, 120).Text = UI.Money(retakeFees);
            UI.Field(r, "Total Fees:", 260, 28, 90, 120).Text = UI.Money(testFees + retakeFees);
            UI.Field(r, "Retake App ID:", 15, 58, 130, 120).Text = isNew ? (retakeFees > 0 ? "(new)" : "N/A") :
                (appt.RetakeTestApplicationID?.ToString() ?? "N/A");
            r.Enabled = retakeFees > 0;

            if (isNew && retakeFees > 0)
                UI.Lbl(this, "The applicant failed this test before: a retake application will be created.", 15, 405, 490).ForeColor = UI.Danger;

            UI.Btn(this, "Close", 280, 425, (s, e) => Close(), 110, 36, false);
            UI.Btn(this, "Save", 400, 425, (s, e) =>
            {
                bool ok = UI.Try(() =>
                {
                    if (isNew) app.ScheduleTest(testType, date.Value, clsGlobal.UserID);
                    else appt.ChangeDate(date.Value);
                });
                if (ok) { UI.Info("Appointment saved successfully."); DialogResult = DialogResult.OK; Close(); }
            }, 110, 36);
        }
    }

    internal class frmTakeTest : Form
    {
        public frmTakeTest(int appointmentID)
        {
            clsTestAppointment appt = clsTestAppointment.Find(appointmentID);
            var app = clsLocalDrivingLicenseApplication.Find(appt.LocalDrivingLicenseApplicationID);
            clsTestType type = clsTestType.Find(appt.TestType);

            UI.SetupDialog(this, "Take Test", 520, 520);
            UI.Title(this, type.Title);
            GroupBox g = UI.Grp(this, "Appointment", 10, 55, 500, 190);
            UI.Field(g, "D.L. App ID:", 15, 28, 130, 330).Text = app.LocalDrivingLicenseApplicationID.ToString();
            UI.Field(g, "License Class:", 15, 58, 130, 330).Text = app.LicenseClass.ClassName;
            UI.Field(g, "Applicant:", 15, 88, 130, 330).Text = app.Person.FullName;
            UI.Field(g, "Trials:", 15, 118, 130, 330).Text = app.TrialsCount(appt.TestType).ToString();
            UI.Field(g, "Date:", 15, 148, 130, 330).Text = appt.AppointmentDate.ToString("dd/MMM/yyyy hh:mm tt");

            GroupBox res = UI.Grp(this, "Result", 10, 250, 500, 210);
            UI.Lbl(res, "Result:", 15, 30);
            var pass = new RadioButton { Text = "Pass", Location = new Point(145, 30), AutoSize = true, Checked = true, Font = UI.Normal, ForeColor = UI.Success };
            var fail = new RadioButton { Text = "Fail", Location = new Point(230, 30), AutoSize = true, Font = UI.Normal, ForeColor = UI.Danger };
            res.Controls.Add(pass); res.Controls.Add(fail);
            bool isWritten = appt.TestType == enTestType.Written;
            UI.Lbl(res, "Score (0-100):", 15, 65);
            NumericUpDown score = UI.Num(res, 145, 65, 90, 0, 100);
            score.Enabled = isWritten;
            if (!isWritten) UI.Lbl(res, "(written test only)", 245, 65).ForeColor = Color.Gray;
            UI.Lbl(res, "Notes:", 15, 100);
            TextBox notes = UI.Txt(res, 145, 100, 335, 500, true, 90);

            UI.Btn(this, "Close", 280, 472, (s, e) => Close(), 110, 36, false);
            UI.Btn(this, "Save", 400, 472, (s, e) =>
            {
                if (!UI.Confirm("After saving, the result cannot be changed. Continue?")) return;
                bool ok = UI.Try(() => appt.TakeTest(pass.Checked, isWritten ? (byte?)score.Value : null,
                    string.IsNullOrWhiteSpace(notes.Text) ? null : notes.Text.Trim(), clsGlobal.UserID));
                if (ok) { UI.Info("Test result saved successfully."); DialogResult = DialogResult.OK; Close(); }
            }, 110, 36);
        }
    }

    internal class frmIssueLicenseFirstTime : Form
    {
        public frmIssueLicenseFirstTime(int ldlAppID)
        {
            UI.SetupDialog(this, "Issue Driving License (First Time)", 740, 470);
            UI.Title(this, "Issue Driving License");
            var info = new ctrlLDLApplicationInfo { Location = new Point(10, 50) };
            Controls.Add(info);
            UI.Lbl(this, "Notes / license conditions:", 15, 318);
            TextBox notes = UI.Txt(this, 15, 345, 715, 500, true, 65);

            UI.Btn(this, "Close", 500, 425, (s, e) => Close(), 110, 36, false);
            UI.Btn(this, "Issue", 620, 425, (s, e) =>
            {
                clsLicense license = null;
                bool ok = UI.Try(() => license = info.LDLApp.IssueLicenseForTheFirstTime(
                    string.IsNullOrWhiteSpace(notes.Text) ? null : notes.Text.Trim(), clsGlobal.UserID));
                if (!ok) return;
                UI.Info($"License issued successfully. License ID = {license.LicenseID}.");
                using (var f = new frmLicenseDetails(license.LicenseID)) f.ShowDialog(this);
                DialogResult = DialogResult.OK;
                Close();
            }, 110, 36);

            Load += (s, e) => info.LoadApplication(ldlAppID);
        }
    }

    /// <summary>Retake test service: enter the failed test's ID, then schedule a new appointment.</summary>
    internal class frmRetakeTest : Form
    {
        public frmRetakeTest()
        {
            UI.SetupDialog(this, "Retake Test", 520, 330);
            UI.Title(this, "Retake Test");
            UI.Lbl(this, "Previous Test ID:", 30, 70);
            TextBox txt = UI.Txt(this, 160, 70, 150, 10);
            txt.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            GroupBox g = UI.Grp(this, "Test", 10, 110, 500, 150);
            Label type = UI.Field(g, "Test Type:", 15, 28, 130, 330);
            Label result = UI.Field(g, "Result:", 15, 58, 130, 330);
            Label appID = UI.Field(g, "D.L. App ID:", 15, 88, 130, 330);
            Label applicant = UI.Field(g, "Applicant:", 15, 118, 130, 330);
            Button schedule = null;
            clsTest test = null;

            UI.Btn(this, "Search", 320, 66, (s, e) =>
            {
                schedule.Enabled = false;
                if (!int.TryParse(txt.Text, out int id) || (test = clsTest.Find(id)) == null) { UI.Warn("Test not found."); return; }
                clsTestAppointment appt = test.Appointment;
                var app = clsLocalDrivingLicenseApplication.Find(appt.LocalDrivingLicenseApplicationID);
                type.Text = clsTestType.Find(appt.TestType).Title;
                result.Text = test.Passed ? "Pass" : "Fail";
                result.ForeColor = test.Passed ? UI.Success : UI.Danger;
                appID.Text = app.LocalDrivingLicenseApplicationID.ToString();
                applicant.Text = app.Person.FullName;
                schedule.Enabled = true;
            }, 100, 32);

            UI.Btn(this, "Close", 210, 280, (s, e) => Close(), 110, 36, false);
            schedule = UI.Btn(this, "Schedule Retake", 330, 280, (s, e) =>
            {
                clsLocalDrivingLicenseApplication app = null;
                if (!UI.Try(() => app = test.GetApplicationForRetake())) return;
                using (var f = new frmScheduleTest(app.LocalDrivingLicenseApplicationID, test.Appointment.TestType))
                    if (f.ShowDialog(this) == DialogResult.OK) Close();
            }, 180, 36);
            schedule.Enabled = false;
        }
    }

    internal class frmListAllApplications : Form
    {
        private readonly ctrlDataList _list = new ctrlDataList { Dock = DockStyle.Fill };

        public frmListAllApplications()
        {
            Text = "All Applications";
            Size = new Size(1200, 620);
            StartPosition = FormStartPosition.CenterParent;
            Font = UI.Normal;
            BackColor = UI.Back;
            Controls.Add(_list);
            UI.Header(this, "All Applications");

            var menu = new ContextMenuStrip();
            menu.Items.Add("Show Details", null, (s, e) => ShowDetails());
            var cancel = menu.Items.Add("Cancel Application", null, (s, e) =>
            {
                clsApplication a = clsApplication.Find(_list.SelectedID);
                if (a == null || !UI.Confirm($"Cancel application {a.ApplicationID}?")) return;
                if (UI.Try(() => a.Cancel())) RefreshList();
            });
            menu.Opening += (s, e) =>
            {
                if (_list.SelectedID < 0) { e.Cancel = true; return; }
                cancel.Enabled = Convert.ToString(_list.SelectedValue("Status")) == "New";
            };
            _list.Menu = menu;
            _list.RowDoubleClicked += (s, e) => ShowDetails();
            Load += (s, e) => RefreshList();
        }

        private void RefreshList() => UI.Try(() => _list.SetData(clsApplication.GetAll()));

        private void ShowDetails()
        {
            if (_list.SelectedID < 0) return;
            var ldl = clsLocalDrivingLicenseApplication.FindByApplicationID(_list.SelectedID);
            Form f;
            if (ldl != null) f = new frmLDLApplicationDetails(ldl.LocalDrivingLicenseApplicationID);
            else
            {
                f = new Form();
                UI.SetupDialog(f, "Application Details", 740, 260);
                UI.Title(f, "Application Details");
                var info = new ctrlApplicationInfo { Location = new Point(10, 50) };
                f.Controls.Add(info);
                info.LoadApplication(_list.SelectedID);
                var form = f;
                UI.Btn(f, "Close", 620, 218, (s, e) => form.Close(), 110, 32, false);
            }
            using (f) f.ShowDialog(this);
            RefreshList();
        }
    }
}
