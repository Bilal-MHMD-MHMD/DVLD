using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Controls;
using DVLDSystem.Global;
using DVLDSystem_Business;

namespace DVLDSystem.People
{
    internal class frmListPeople : Form
    {
        private readonly ctrlDataList _list = new ctrlDataList { Dock = DockStyle.Fill };

        public frmListPeople()
        {
            Text = "Manage People";
            Size = new Size(1150, 650);
            StartPosition = FormStartPosition.CenterParent;
            Font = UI.Normal;
            BackColor = UI.Back;
            Controls.Add(_list);
            UI.Header(this, "Manage People");

            _list.AddButton("+ Add Person", (s, e) => AddNew());
            var menu = new ContextMenuStrip();
            menu.Items.Add("Show Details", null, (s, e) => ShowDetails());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Add New Person", null, (s, e) => AddNew());
            menu.Items.Add("Edit", null, (s, e) => Edit());
            menu.Items.Add("Delete", null, (s, e) => Delete());
            _list.Menu = menu;
            _list.RowDoubleClicked += (s, e) => ShowDetails();
            Load += (s, e) => RefreshList();
        }

        private void RefreshList() => UI.Try(() => _list.SetData(clsPerson.GetAll()));

        private void ShowDetails()
        {
            if (_list.SelectedID < 0) return;
            using (var f = new frmPersonDetails(_list.SelectedID)) f.ShowDialog(this);
            RefreshList();
        }

        private void AddNew()
        {
            using (var f = new frmAddEditPerson()) f.ShowDialog(this);
            RefreshList();
        }

        private void Edit()
        {
            if (_list.SelectedID < 0) return;
            using (var f = new frmAddEditPerson(_list.SelectedID)) f.ShowDialog(this);
            RefreshList();
        }

        private void Delete()
        {
            int id = _list.SelectedID;
            if (id < 0 || !UI.Confirm($"Are you sure you want to delete person [{id}]?")) return;
            clsPerson p = clsPerson.Find(id);
            if (UI.Try(() => clsPerson.Delete(id)))
            {
                clsGlobal.TryDeleteStoredImage(p?.ImagePath);
                UI.Info("Person deleted successfully.");
                RefreshList();
            }
        }
    }

    internal class frmPersonDetails : Form
    {
        public frmPersonDetails(int personID)
        {
            UI.SetupDialog(this, "Person Details", 740, 330);
            UI.Title(this, "Person Details");
            var card = new ctrlPersonCard { Location = new Point(10, 55) };
            Controls.Add(card);
            UI.Btn(this, "Close", 620, 290, (s, e) => Close(), 110, 32, false);
            Load += (s, e) => card.LoadPerson(personID);
        }
    }

    internal class frmAddEditPerson : Form
    {
        private readonly clsPerson _person;
        private readonly bool _isNew;
        private string _newImageSource;      // picture chosen in this session (not yet copied)
        private bool _imageRemoved;

        private readonly TextBox _nationalNo, _first, _second, _third, _last, _phone, _email, _address;
        private readonly DateTimePicker _dob;
        private readonly RadioButton _male, _female;
        private readonly ComboBox _country;
        private readonly PictureBox _pic;
        private readonly LinkLabel _lnkRemove;
        private readonly Label _lblID;
        private readonly ErrorProvider _err = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

        public int SavedPersonID { get; private set; } = -1;

        public frmAddEditPerson() : this(-1) { }

        public frmAddEditPerson(int personID)
        {
            _isNew = personID <= 0;
            _person = _isNew ? new clsPerson() : clsPerson.Find(personID);

            UI.SetupDialog(this, _isNew ? "Add New Person" : "Update Person", 780, 470);
            UI.Title(this, _isNew ? "Add New Person" : "Update Person");
            _lblID = UI.Field(this, "Person ID:", 20, 52, 90, 150);

            GroupBox g = UI.Grp(this, "Personal Information", 10, 80, 760, 330);
            UI.Lbl(g, "Name:", 15, 32);
            UI.Lbl(g, "First", 110, 14).ForeColor = Color.Gray;
            UI.Lbl(g, "Second", 245, 14).ForeColor = Color.Gray;
            UI.Lbl(g, "Third (optional)", 380, 14).ForeColor = Color.Gray;
            UI.Lbl(g, "Last", 515, 14).ForeColor = Color.Gray;
            _first = UI.Txt(g, 110, 32, 125, 20);
            _second = UI.Txt(g, 245, 32, 125, 20);
            _third = UI.Txt(g, 380, 32, 125, 20);
            _last = UI.Txt(g, 515, 32, 125, 20);

            UI.Lbl(g, "National No:", 15, 72);
            _nationalNo = UI.Txt(g, 110, 72, 160, 20);
            UI.Lbl(g, "Date of Birth:", 300, 72);
            _dob = UI.Dtp(g, 400, 72, 160);
            _dob.MaxDate = DateTime.Today.AddYears(-16);
            _dob.MinDate = new DateTime(1900, 1, 1);

            UI.Lbl(g, "Gender:", 15, 110);
            _male = new RadioButton { Text = "Male", Location = new Point(110, 110), AutoSize = true, Checked = true, Font = UI.Normal, ForeColor = Color.Black };
            _female = new RadioButton { Text = "Female", Location = new Point(180, 110), AutoSize = true, Font = UI.Normal, ForeColor = Color.Black };
            g.Controls.Add(_male); g.Controls.Add(_female);
            _male.CheckedChanged += (s, e) => RefreshPicture();
            UI.Lbl(g, "Phone:", 300, 110);
            _phone = UI.Txt(g, 400, 110, 160, 20);

            UI.Lbl(g, "Email:", 15, 148);
            _email = UI.Txt(g, 110, 148, 170, 50);
            UI.Lbl(g, "Country:", 300, 148);
            _country = UI.Cbo(g, 400, 148, 160);

            UI.Lbl(g, "Address:", 15, 186);
            _address = UI.Txt(g, 110, 186, 450, 500, true, 80);

            _pic = UI.Pic(g, 590, 70, 150, 170);
            UI.Link(g, "Set Image", 590, 250, (s, e) => ChooseImage());
            _lnkRemove = UI.Link(g, "Remove Image", 670, 250, (s, e) => { _newImageSource = null; _imageRemoved = true; RefreshPicture(); });

            UI.Btn(this, "Close", 540, 422, (s, e) => Close(), 110, 36, false);
            UI.Btn(this, "Save", 660, 422, (s, e) => Save(), 110, 36);

            _nationalNo.Validating += (s, e) =>
            {
                string no = _nationalNo.Text.Trim();
                _err.SetError(_nationalNo, no == "" ? "Required" :
                    clsPerson.IsNationalNoUsed(no, _person?.PersonID ?? -1) ? "This National No is already used by another person" : "");
            };
            foreach (var t in new[] { _first, _second, _last, _phone, _address })
                t.Validating += (s, e) => _err.SetError((Control)s, ((Control)s).Text.Trim() == "" ? "Required" : "");
            _phone.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && e.KeyChar != '+') e.Handled = true; };

            Load += (s, e) => LoadData();
        }

        private void LoadData()
        {
            if (_person == null) { UI.Error("Person not found."); Close(); return; }

            DataTable countries = clsCountry.GetAll();
            _country.DisplayMember = "CountryName";
            _country.ValueMember = "CountryID";
            _country.DataSource = countries;

            if (_isNew)
            {
                _lblID.Text = "N/A";
                _dob.Value = _dob.MaxDate;
                clsCountry def = clsCountry.Find("Jordan");
                if (def != null) _country.SelectedValue = def.CountryID;
            }
            else
            {
                _lblID.Text = _person.PersonID.ToString();
                _first.Text = _person.FirstName; _second.Text = _person.SecondName;
                _third.Text = _person.ThirdName; _last.Text = _person.LastName;
                _nationalNo.Text = _person.NationalNo;
                _dob.Value = _person.DateOfBirth < _dob.MinDate ? _dob.MinDate : (_person.DateOfBirth > _dob.MaxDate ? _dob.MaxDate : _person.DateOfBirth);
                _male.Checked = _person.Gender == 0; _female.Checked = _person.Gender == 1;
                _phone.Text = _person.Phone; _email.Text = _person.Email; _address.Text = _person.Address;
                _country.SelectedValue = _person.NationalityCountryID;
            }
            RefreshPicture();
        }

        private byte Gender => (byte)(_female.Checked ? 1 : 0);

        private void RefreshPicture()
        {
            string path = _newImageSource ?? (_imageRemoved ? null : _person?.ImagePath);
            _pic.Image = UI.PersonImage(path, Gender);
            _lnkRemove.Visible = path != null;
        }

        private void ChooseImage()
        {
            using (var dlg = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp;*.gif", Title = "Choose a photo" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (UI.LoadImageNoLock(dlg.FileName) == null) { UI.Warn("This file is not a valid image."); return; }
                _newImageSource = dlg.FileName;
                _imageRemoved = false;
                RefreshPicture();
            }
        }

        private void Save()
        {
            if (!ValidateChildren(ValidationConstraints.Enabled | ValidationConstraints.Visible) ||
                HasErrors(this))
            {
                UI.Warn("Some fields are not valid. Hover over the red icons to see why.", "Validation");
                return;
            }

            string oldImage = _person.ImagePath;
            string copiedImage = null;

            bool ok = UI.Try(() =>
            {
                if (_newImageSource != null)
                {
                    copiedImage = clsGlobal.CopyImageToStore(_newImageSource);
                    _person.ImagePath = copiedImage;
                }
                else if (_imageRemoved) _person.ImagePath = null;

                _person.NationalNo = _nationalNo.Text.Trim();
                _person.FirstName = _first.Text; _person.SecondName = _second.Text;
                _person.ThirdName = _third.Text; _person.LastName = _last.Text;
                _person.DateOfBirth = _dob.Value.Date;
                _person.Gender = Gender;
                _person.Phone = _phone.Text; _person.Email = _email.Text; _person.Address = _address.Text;
                _person.NationalityCountryID = _country.SelectedValue is int c ? c : -1;

                if (!_person.Save()) throw new Exception("The person could not be saved.");
            });

            if (!ok)
            {
                if (copiedImage != null) { clsGlobal.TryDeleteStoredImage(copiedImage); _person.ImagePath = oldImage; }
                return;
            }

            if ((copiedImage != null || _imageRemoved) && oldImage != _person.ImagePath) clsGlobal.TryDeleteStoredImage(oldImage);
            _newImageSource = null; _imageRemoved = false;
            SavedPersonID = _person.PersonID;
            _lblID.Text = _person.PersonID.ToString();
            Text = "Update Person";
            UI.Info("Data saved successfully.");
            DialogResult = DialogResult.OK;
            Close();
        }

        private bool HasErrors(Control parent)
        {
            foreach (Control c in parent.Controls)
                if (_err.GetError(c) != "" || HasErrors(c)) return true;
            return false;
        }
    }
}
