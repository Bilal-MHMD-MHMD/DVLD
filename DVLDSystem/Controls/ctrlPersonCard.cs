using System;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Global;
using DVLDSystem.People;
using DVLDSystem_Business;

namespace DVLDSystem.Controls
{
    /// <summary>Shows a person's information and photo.</summary>
    internal class ctrlPersonCard : UserControl
    {
        private readonly Label _id, _name, _nationalNo, _gender, _email, _address, _dob, _phone, _country;
        private readonly PictureBox _pic;
        private readonly LinkLabel _lnkEdit;

        public clsPerson Person { get; private set; }
        public int PersonID => Person?.PersonID ?? -1;

        /// <summary>Raised after the person was edited from the card.</summary>
        public event EventHandler PersonChanged;

        public ctrlPersonCard()
        {
            Size = new Size(720, 235);
            Font = UI.Normal;
            GroupBox g = UI.Grp(this, "Person Information", 0, 0, 720, 235);

            _id = UI.Field(g, "Person ID:", 15, 28, 110, 150);
            _name = UI.Field(g, "Name:", 15, 58, 110, 420);
            _nationalNo = UI.Field(g, "National No:", 15, 88, 110, 150);
            _gender = UI.Field(g, "Gender:", 15, 118, 110, 150);
            _email = UI.Field(g, "Email:", 15, 148, 110, 420);
            _address = UI.Field(g, "Address:", 15, 178, 110, 420);
            _dob = UI.Field(g, "Date of Birth:", 285, 88, 110, 150);
            _phone = UI.Field(g, "Phone:", 285, 118, 110, 150);
            _country = UI.Field(g, "Country:", 285, 28, 110, 150);
            _pic = UI.Pic(g, 570, 25, 130, 160);
            _lnkEdit = UI.Link(g, "Edit Person Info", 580, 195, (s, e) => EditPerson());
            _lnkEdit.Enabled = false;
        }

        public bool AllowEdit { get => _lnkEdit.Visible; set => _lnkEdit.Visible = value; }

        public bool LoadPerson(int personID) => Show(clsPerson.Find(personID), $"No person with ID {personID} was found.");
        public bool LoadPerson(string nationalNo) => Show(clsPerson.Find(nationalNo), $"No person with National No '{nationalNo}' was found.");

        private bool Show(clsPerson p, string notFoundMessage)
        {
            if (p == null)
            {
                Reset();
                UI.Warn(notFoundMessage, "Not found");
                return false;
            }
            Person = p;
            _id.Text = p.PersonID.ToString();
            _name.Text = p.FullName;
            _nationalNo.Text = p.NationalNo;
            _gender.Text = p.GenderText;
            _email.Text = string.IsNullOrEmpty(p.Email) ? "-" : p.Email;
            _address.Text = p.Address;
            _dob.Text = UI.Date(p.DateOfBirth);
            _phone.Text = p.Phone;
            _country.Text = p.Country?.CountryName ?? UI.Unknown;
            _pic.Image = UI.PersonImage(p.ImagePath, p.Gender);
            _lnkEdit.Enabled = clsGlobal.Can(enPermissions.ManagePeople);
            return true;
        }

        public void Reset()
        {
            Person = null;
            foreach (var l in new[] { _id, _name, _nationalNo, _gender, _email, _address, _dob, _phone, _country }) l.Text = UI.Unknown;
            _pic.Image = UI.DefaultPersonImage(0);
            _lnkEdit.Enabled = false;
        }

        private void EditPerson()
        {
            if (Person == null) return;
            using (var f = new frmAddEditPerson(Person.PersonID))
                f.ShowDialog(FindForm());
            LoadPerson(Person.PersonID);
            PersonChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Person card with a search bar (by National No or Person ID) and an "Add new person" button.</summary>
    internal class ctrlPersonCardWithFilter : UserControl
    {
        private readonly GroupBox _filter;
        private readonly ComboBox _cboBy;
        private readonly TextBox _txt;
        public readonly ctrlPersonCard Card = new ctrlPersonCard();

        public event EventHandler<int> PersonSelected;

        public int PersonID => Card.PersonID;
        public clsPerson Person => Card.Person;

        public ctrlPersonCardWithFilter()
        {
            Size = new Size(720, 315);
            Font = UI.Normal;
            _filter = UI.Grp(this, "Find Person", 0, 0, 720, 70);
            UI.Lbl(_filter, "Find by:", 15, 30);
            _cboBy = UI.Cbo(_filter, 80, 28, 130);
            _cboBy.Items.AddRange(new object[] { "National No", "Person ID" });
            _cboBy.SelectedIndex = 0;
            _txt = UI.Txt(_filter, 220, 28, 200, 20);
            _txt.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Find(); } };
            _txt.KeyPress += (s, e) =>
            {
                if (_cboBy.SelectedIndex == 1 && !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true;
            };
            UI.Btn(_filter, "Search", 430, 24, (s, e) => Find(), 100, 32);
            UI.Btn(_filter, "+ Add New", 540, 24, (s, e) => AddNew(), 110, 32, false);

            Card.Location = new Point(0, 78);
            Card.PersonChanged += (s, e) => PersonSelected?.Invoke(this, Card.PersonID);
            Controls.Add(Card);
            Card.Reset();
        }

        public bool FilterEnabled { get => _filter.Enabled; set => _filter.Enabled = value; }

        public void FocusSearch() => _txt.Focus();

        public void LoadPerson(int personID)
        {
            _cboBy.SelectedIndex = 1;
            _txt.Text = personID.ToString();
            if (Card.LoadPerson(personID)) PersonSelected?.Invoke(this, personID);
        }

        private void Find()
        {
            string value = _txt.Text.Trim();
            if (value == "") { UI.Warn("Please enter a value to search for.", "Find Person"); return; }
            bool found = _cboBy.SelectedIndex == 0
                ? Card.LoadPerson(value)
                : int.TryParse(value, out int id) && Card.LoadPerson(id);
            if (found) PersonSelected?.Invoke(this, Card.PersonID);
        }

        private void AddNew()
        {
            using (var f = new frmAddEditPerson())
            {
                if (f.ShowDialog(FindForm()) == DialogResult.OK && f.SavedPersonID > 0)
                    LoadPerson(f.SavedPersonID);
            }
        }
    }
}
