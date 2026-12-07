using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DVLDSystem.Global;

namespace DVLDSystem.Controls
{
    /// <summary>
    /// Reusable list: a grid with "Filter by [column] [value]", a record counter,
    /// optional header buttons and a right-click menu. The first column is treated as the row ID.
    /// </summary>
    internal class ctrlDataList : UserControl
    {
        private readonly Panel _top = new Panel { Dock = DockStyle.Top, Height = 46 };
        private readonly ComboBox _cboColumn = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170, Location = new Point(80, 11) };
        private readonly TextBox _txtValue = new TextBox { Width = 200, Location = new Point(260, 11), Visible = false };
        private readonly ComboBox _cboValue = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Location = new Point(260, 11), Visible = false };
        private readonly FlowLayoutPanel _buttons = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.RightToLeft, Width = 400, Padding = new Padding(0, 5, 0, 0) };
        private readonly Label _lblCount = new Label { Dock = DockStyle.Bottom, Height = 26, TextAlign = ContentAlignment.MiddleLeft, Font = UI.Bold };
        public readonly DataGridView Grid = new DataGridView();

        private DataTable _table;
        private DataView _view;

        public event EventHandler RowDoubleClicked;

        public ctrlDataList()
        {
            Font = UI.Normal;
            BackColor = UI.Back;

            Grid.Dock = DockStyle.Fill;
            Grid.ReadOnly = true;
            Grid.AllowUserToAddRows = false;
            Grid.AllowUserToDeleteRows = false;
            Grid.AllowUserToResizeRows = false;
            Grid.MultiSelect = false;
            Grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            Grid.RowHeadersVisible = false;
            Grid.BackgroundColor = Color.White;
            Grid.BorderStyle = BorderStyle.FixedSingle;
            Grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            Grid.EnableHeadersVisualStyles = false;
            Grid.ColumnHeadersDefaultCellStyle.BackColor = UI.Primary;
            Grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            Grid.ColumnHeadersDefaultCellStyle.Font = UI.Bold;
            Grid.ColumnHeadersHeight = 34;
            Grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            Grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 245, 250);
            Grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(180, 205, 230);
            Grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            Grid.RowTemplate.Height = 28;
            Grid.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                    Grid.CurrentCell = Grid.Rows[e.RowIndex].Cells[Math.Max(e.ColumnIndex, 0)];
            };
            Grid.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) RowDoubleClicked?.Invoke(this, EventArgs.Empty); };
            Grid.DataBindingComplete += (s, e) => FormatColumns();

            _top.Controls.Add(new Label { Text = "Filter by:", Location = new Point(8, 14), AutoSize = true, Font = UI.Bold });
            _top.Controls.Add(_cboColumn);
            _top.Controls.Add(_txtValue);
            _top.Controls.Add(_cboValue);
            _top.Controls.Add(_buttons);

            _cboColumn.SelectedIndexChanged += (s, e) => OnFilterColumnChanged();
            _txtValue.TextChanged += (s, e) => ApplyFilter();
            _cboValue.SelectedIndexChanged += (s, e) => ApplyFilter();

            Controls.Add(Grid);
            Controls.Add(_lblCount);
            Controls.Add(_top);
        }

        /// <summary>Adds a button to the right side of the filter bar.</summary>
        public Button AddButton(string text, EventHandler click, int width = 120)
        {
            var b = UI.Btn(_buttons, text, 0, 0, click, width, 32);
            b.Margin = new Padding(6, 0, 6, 0);
            return b;
        }

        public ContextMenuStrip Menu
        {
            get => Grid.ContextMenuStrip;
            set => Grid.ContextMenuStrip = value;
        }

        public void SetData(DataTable table)
        {
            string selectedColumn = _cboColumn.SelectedItem as string;
            string filterText = _txtValue.Text;
            object filterValue = _cboValue.SelectedItem;
            int selectedID = SelectedID;

            _table = table;
            _view = new DataView(table);
            Grid.DataSource = _view;

            _cboColumn.Items.Clear();
            _cboColumn.Items.Add("None");
            foreach (DataColumn c in table.Columns) _cboColumn.Items.Add(c.ColumnName);
            _cboColumn.SelectedItem = selectedColumn != null && _cboColumn.Items.Contains(selectedColumn) ? selectedColumn : "None";

            if (_txtValue.Visible) _txtValue.Text = filterText;
            if (_cboValue.Visible && filterValue != null && _cboValue.Items.Contains(filterValue)) _cboValue.SelectedItem = filterValue;
            ApplyFilter();
            SelectID(selectedID);
        }

        /// <summary>Pre-selects a filter column and (for list columns) a value, e.g. ("Status", "New").</summary>
        public void SetFilter(string column, string value = null)
        {
            if (!_cboColumn.Items.Contains(column)) return;
            _cboColumn.SelectedItem = column;
            if (value == null) return;
            if (_cboValue.Visible && _cboValue.Items.Contains(value)) _cboValue.SelectedItem = value;
            else if (_txtValue.Visible) _txtValue.Text = value;
        }

        public int SelectedID =>
            Grid.CurrentRow != null && Grid.CurrentRow.Index >= 0 && Grid.Columns.Count > 0
                ? Convert.ToInt32(Grid.CurrentRow.Cells[0].Value) : -1;

        public DataRowView SelectedRow => Grid.CurrentRow?.DataBoundItem as DataRowView;

        public object SelectedValue(string column) => SelectedRow?[column];

        private void SelectID(int id)
        {
            if (id < 0) return;
            foreach (DataGridViewRow r in Grid.Rows)
                if (Convert.ToInt32(r.Cells[0].Value) == id) { Grid.CurrentCell = r.Cells[0]; return; }
        }

        private void OnFilterColumnChanged()
        {
            string col = _cboColumn.SelectedItem as string;
            _txtValue.Visible = _cboValue.Visible = false;
            _txtValue.Text = "";
            if (col == null || col == "None" || _table == null) { ApplyFilter(); return; }

            DataColumn dc = _table.Columns[col];
            if (dc.DataType == typeof(bool))
            {
                _cboValue.Items.Clear();
                _cboValue.Items.AddRange(new object[] { "All", "Yes", "No" });
                _cboValue.SelectedIndex = 0;
                _cboValue.Visible = true;
            }
            else if (dc.DataType == typeof(string) && IsListColumn(dc))
            {
                _cboValue.Items.Clear();
                _cboValue.Items.Add("All");
                foreach (var v in _table.AsEnumerable().Select(r => Convert.ToString(r[dc])).Distinct().OrderBy(v => v))
                    _cboValue.Items.Add(v);
                _cboValue.SelectedIndex = 0;
                _cboValue.Visible = true;
            }
            else
            {
                _txtValue.Visible = true;
                _txtValue.Focus();
            }
            ApplyFilter();
        }

        private bool IsListColumn(DataColumn dc)
        {
            string n = dc.ColumnName;
            return n == "Status" || n == "Gender" || n == "ClassName" || n == "ApplicationType" || n == "Nationality" || n == "IssueReason";
        }

        private void ApplyFilter()
        {
            if (_view == null) return;
            string col = _cboColumn.SelectedItem as string;
            string filter = "";

            if (!string.IsNullOrEmpty(col) && col != "None")
            {
                DataColumn dc = _table.Columns[col];
                string esc = "[" + col.Replace("]", "]]") + "]";
                if (_cboValue.Visible)
                {
                    string v = _cboValue.SelectedItem as string;
                    if (v != null && v != "All")
                        filter = dc.DataType == typeof(bool) ? $"{esc} = {(v == "Yes" ? "true" : "false")}" : $"{esc} = '{v.Replace("'", "''")}'";
                }
                else
                {
                    string t = _txtValue.Text.Trim();
                    if (t != "")
                    {
                        if (IsNumeric(dc.DataType))
                            filter = decimal.TryParse(t, out decimal d) ? $"{esc} = {d}" : "1 = 0";
                        else if (dc.DataType == typeof(DateTime))
                            filter = $"CONVERT({esc}, 'System.String') LIKE '%{EscapeLike(t)}%'";
                        else
                            filter = $"{esc} LIKE '%{EscapeLike(t)}%'";
                    }
                }
            }

            try { _view.RowFilter = filter; } catch { _view.RowFilter = "1 = 0"; }
            _lblCount.Text = "  # Records: " + _view.Count;
        }

        private static bool IsNumeric(Type t) =>
            t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte) || t == typeof(decimal) || t == typeof(double);

        private static string EscapeLike(string s) =>
            s.Replace("'", "''").Replace("[", "[[]").Replace("%", "[%]").Replace("*", "[*]");

        private void FormatColumns()
        {
            foreach (DataGridViewColumn c in Grid.Columns)
            {
                if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "dd/MMM/yyyy";
                if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "0.##";
            }
        }
    }
}
