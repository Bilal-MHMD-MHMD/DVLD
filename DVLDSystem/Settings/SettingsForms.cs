using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using DVLDSystem.Controls;
using DVLDSystem.Global;
using DVLDSystem_Business;

namespace DVLDSystem.Settings
{
    /// <summary>Generic list window: a title, a data source and an optional "Edit" action for the selected row.</summary>
    internal class frmSimpleList : Form
    {
        protected readonly ctrlDataList List = new ctrlDataList { Dock = DockStyle.Fill };
        private readonly Func<DataTable> _source;

        public frmSimpleList(string title, Func<DataTable> source, Func<int, Form> editForm = null, int width = 950, int height = 520)
        {
            _source = source;
            Text = title;
            Size = new Size(width, height);
            StartPosition = FormStartPosition.CenterParent;
            Font = UI.Normal;
            BackColor = UI.Back;
            Controls.Add(List);
            UI.Header(this, title);

            if (editForm != null)
            {
                var menu = new ContextMenuStrip();
                Action edit = () =>
                {
                    if (List.SelectedID < 0) return;
                    using (Form f = editForm(List.SelectedID)) f.ShowDialog(this);
                    RefreshList();
                };
                menu.Items.Add("Edit", null, (s, e) => edit());
                List.Menu = menu;
                List.RowDoubleClicked += (s, e) => edit();
            }
            Load += (s, e) => RefreshList();
        }

        public void RefreshList() => UI.Try(() => List.SetData(_source()));
    }

    internal class frmEditApplicationType : Form
    {
        public frmEditApplicationType(int id)
        {
            clsApplicationType type = clsApplicationType.Find(id);
            UI.SetupDialog(this, "Update Application Type", 520, 240);
            UI.Title(this, "Update Application Type");
            UI.Field(this, "ID:", 30, 65, 80, 100).Text = id.ToString();
            UI.Lbl(this, "Title:", 30, 100);
            TextBox title = UI.Txt(this, 110, 100, 370, 150);
            UI.Lbl(this, "Fees ($):", 30, 140);
            NumericUpDown fees = UI.Num(this, 110, 140, 150, 0, 100000, 2);
            title.Text = type.Title;
            fees.Value = type.Fees;
            UI.Btn(this, "Close", 250, 190, (s, e) => Close(), 110, 34, false);
            UI.Btn(this, "Save", 370, 190, (s, e) =>
            {
                type.Title = title.Text; type.Fees = fees.Value;
                if (UI.Try(() => type.Save())) { UI.Info("Saved successfully."); Close(); }
            }, 110, 34);
        }
    }

    internal class frmEditTestType : Form
    {
        public frmEditTestType(int id)
        {
            clsTestType type = clsTestType.Find(id);
            UI.SetupDialog(this, "Update Test Type", 520, 330);
            UI.Title(this, "Update Test Type");
            UI.Field(this, "ID:", 30, 65, 80, 100).Text = id.ToString();
            UI.Lbl(this, "Title:", 30, 100);
            TextBox title = UI.Txt(this, 120, 100, 360, 100);
            UI.Lbl(this, "Description:", 30, 140);
            TextBox desc = UI.Txt(this, 120, 140, 360, 500, true, 80);
            UI.Lbl(this, "Fees ($):", 30, 232);
            NumericUpDown fees = UI.Num(this, 120, 232, 150, 0, 100000, 2);
            title.Text = type.Title; desc.Text = type.Description; fees.Value = type.Fees;
            UI.Btn(this, "Close", 250, 280, (s, e) => Close(), 110, 34, false);
            UI.Btn(this, "Save", 370, 280, (s, e) =>
            {
                type.Title = title.Text; type.Description = desc.Text; type.Fees = fees.Value;
                if (UI.Try(() => type.Save())) { UI.Info("Saved successfully."); Close(); }
            }, 110, 34);
        }
    }

    internal class frmEditLicenseClass : Form
    {
        public frmEditLicenseClass(int id)
        {
            clsLicenseClass c = clsLicenseClass.Find(id);
            UI.SetupDialog(this, "Update License Class", 560, 330);
            UI.Title(this, "Update License Class");
            UI.Field(this, "Class:", 30, 60, 150, 360).Text = c.ClassName;
            UI.Field(this, "Description:", 30, 90, 150, 360).Text = c.ClassDescription;
            UI.Lbl(this, "Minimum Age:", 30, 130);
            NumericUpDown age = UI.Num(this, 180, 130, 120, 16, 100);
            UI.Lbl(this, "Validity (years):", 30, 170);
            NumericUpDown validity = UI.Num(this, 180, 170, 120, 1, 50);
            UI.Lbl(this, "Class Fees ($):", 30, 210);
            NumericUpDown fees = UI.Num(this, 180, 210, 120, 0, 100000, 2);
            age.Value = c.MinimumAllowedAge; validity.Value = c.DefaultValidityLength; fees.Value = c.ClassFees;
            UI.Btn(this, "Close", 290, 280, (s, e) => Close(), 110, 34, false);
            UI.Btn(this, "Save", 410, 280, (s, e) =>
            {
                c.MinimumAllowedAge = (byte)age.Value; c.DefaultValidityLength = (byte)validity.Value; c.ClassFees = fees.Value;
                if (UI.Try(() => c.Save())) { UI.Info("Saved successfully."); Close(); }
            }, 110, 34);
        }
    }

    internal class frmSystemSettings : Form
    {
        public frmSystemSettings()
        {
            UI.SetupDialog(this, "System Settings", 520, 220);
            UI.Title(this, "System Settings");
            UI.Lbl(this, "International license validity (years):", 30, 75);
            NumericUpDown years = UI.Num(this, 330, 75, 100, 1, 10);
            UI.Lbl(this, "Photos folder:", 30, 115);
            UI.Lbl(this, clsGlobal.ImagesFolder, 140, 115, 350).AutoEllipsis = true;
            Load += (s, e) => UI.Try(() => years.Value = clsSettings.InternationalLicenseValidityYears);
            UI.Btn(this, "Close", 250, 170, (s, e) => Close(), 110, 34, false);
            UI.Btn(this, "Save", 370, 170, (s, e) =>
            {
                if (UI.Try(() => clsSettings.InternationalLicenseValidityYears = (int)years.Value)) { UI.Info("Saved successfully."); Close(); }
            }, 110, 34);
        }
    }
}
