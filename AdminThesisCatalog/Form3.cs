using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace AdminThesisCatalog
{
    public partial class Form3 : Form
    {
        private string connectionString = "server=localhost;user id=root;password=;database=thesis_catalogdb";

        public Form3()
        {
            InitializeComponent(); // Always first

            // Load thesis data
            LoadThesisData();

            // Add Edit/Delete buttons if they don't exist
            AddActionButtons();

            // Attach event handlers safely
            // Only attach if not already attached
            dataGridView1.CellClick -= DataGridView1_CellClick;
            dataGridView1.CellClick += DataGridView1_CellClick;

            addThesisBtn.Click -= addThesisBtn_Click;
            addThesisBtn.Click += addThesisBtn_Click;
        }


        // =======================
        // Load thesis catalog
        // =======================
        private void LoadThesisData()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = @"SELECT ths_title AS Title, 
                                            ths_author AS Author, 
                                            ths_year AS Year,
                                            ths_department AS Department,
                                            ths_abstract AS Abstract
                                     FROM thesis_catalog";

                    MySqlDataAdapter adapter = new MySqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dataGridView1.DataSource = dt;
                    dataGridView1.AllowUserToAddRows = false;
                    dataGridView1.ReadOnly = true;
                    dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                    dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                    dataGridView1.ClearSelection();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading thesis data: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =======================
        // Add Edit/Delete buttons
        // =======================
        private void AddActionButtons()
        {
            if (!dataGridView1.Columns.Contains("Edit"))
            {
                var editBtn = new DataGridViewButtonColumn()
                {
                    HeaderText = "Edit",
                    Name = "Edit",
                    Text = "Edit",
                    UseColumnTextForButtonValue = true,
                    FlatStyle = FlatStyle.Flat,
                    DefaultCellStyle = { BackColor = Color.LightGreen, ForeColor = Color.Black }
                };
                dataGridView1.Columns.Add(editBtn);
            }

            if (!dataGridView1.Columns.Contains("Delete"))
            {
                var deleteBtn = new DataGridViewButtonColumn()
                {
                    HeaderText = "Delete",
                    Name = "Delete",
                    Text = "Delete",
                    UseColumnTextForButtonValue = true,
                    FlatStyle = FlatStyle.Flat,
                    DefaultCellStyle = { BackColor = Color.LightCoral, ForeColor = Color.Black }
                };
                dataGridView1.Columns.Add(deleteBtn);
            }
        }

        // =======================
        // Handle Edit/Delete clicks
        // =======================
        private void DataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string columnName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (columnName != "Edit" && columnName != "Delete") return;

            string title = dataGridView1.Rows[e.RowIndex].Cells["Title"].Value.ToString();
            string author = dataGridView1.Rows[e.RowIndex].Cells["Author"].Value.ToString();
            string year = dataGridView1.Rows[e.RowIndex].Cells["Year"].Value.ToString();
            string department = dataGridView1.Rows[e.RowIndex].Cells["Department"].Value.ToString();
            string abs = dataGridView1.Rows[e.RowIndex].Cells["Abstract"].Value.ToString();

            if (columnName == "Edit")
                EditThesis(title, author, year, department, abs);
            else if (columnName == "Delete")
                DeleteThesis(title);
        }

        // =======================
        // Edit Thesis
        // =======================
        private void EditThesis(string title, string author, string year, string department, string abs)
        {
            using (Form editForm = new Form())
            {
                editForm.Width = 400;
                editForm.Height = 320;
                editForm.Text = "Edit Thesis";
                editForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                editForm.StartPosition = FormStartPosition.CenterScreen;

                var lblTitle = new Label() { Left = 20, Top = 20, Text = "Title:", AutoSize = true };
                var txtTitle = new TextBox() { Left = 120, Top = 20, Width = 240, Text = title };

                var lblAuthor = new Label() { Left = 20, Top = 60, Text = "Author:", AutoSize = true };
                var txtAuthor = new TextBox() { Left = 120, Top = 60, Width = 240, Text = author };

                var lblYear = new Label() { Left = 20, Top = 100, Text = "Year:", AutoSize = true };
                var txtYear = new TextBox() { Left = 120, Top = 100, Width = 240, Text = year };

                var lblDept = new Label() { Left = 20, Top = 140, Text = "Department:", AutoSize = true };
                var cmbDept = new ComboBox() { Left = 120, Top = 140, Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
                cmbDept.Items.AddRange(new string[] { "IT", "CE", "EE" });
                cmbDept.SelectedItem = department;

                var lblAbstract = new Label() { Left = 20, Top = 180, Text = "Abstract:", AutoSize = true };
                var txtAbstract = new TextBox() { Left = 120, Top = 180, Width = 240, Height = 40, Multiline = true, Text = abs };

                var okButton = new Button() { Text = "Save", Left = 120, Width = 80, Top = 230, DialogResult = DialogResult.OK };
                var cancelButton = new Button() { Text = "Cancel", Left = 220, Width = 80, Top = 230, DialogResult = DialogResult.Cancel };

                editForm.Controls.AddRange(new Control[] { lblTitle, txtTitle, lblAuthor, txtAuthor, lblYear, txtYear, lblDept, cmbDept, lblAbstract, txtAbstract, okButton, cancelButton });
                editForm.AcceptButton = okButton;
                editForm.CancelButton = cancelButton;

                if (editForm.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();
                            string updateQuery = @"UPDATE thesis_catalog 
                                                   SET ths_title=@title, ths_author=@author, ths_year=@year, 
                                                       ths_department=@department, ths_abstract=@abstract
                                                   WHERE ths_title=@originalTitle";
                            using (MySqlCommand cmd = new MySqlCommand(updateQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@title", txtTitle.Text);
                                cmd.Parameters.AddWithValue("@author", txtAuthor.Text);
                                cmd.Parameters.AddWithValue("@year", txtYear.Text);
                                cmd.Parameters.AddWithValue("@department", cmbDept.SelectedItem.ToString());
                                cmd.Parameters.AddWithValue("@abstract", txtAbstract.Text);
                                cmd.Parameters.AddWithValue("@originalTitle", title);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        LoadThesisData();
                        MessageBox.Show("Thesis updated successfully.", "Updated", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error updating thesis: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        // =======================
        // Delete Thesis
        // =======================
        private void DeleteThesis(string title)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string checkQuery = "SELECT ths_status FROM thesis_catalog WHERE ths_title=@title";
                    using (MySqlCommand checkCmd = new MySqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@title", title);
                        string status = checkCmd.ExecuteScalar()?.ToString();
                        if (status == "Borrowed" || status == "Approved")
                        {
                            MessageBox.Show("Cannot delete a thesis that is currently borrowed or approved.", "Delete Denied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    DialogResult dr = MessageBox.Show($"Are you sure you want to delete the thesis \"{title}\"?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (dr == DialogResult.Yes)
                    {
                        string deleteQuery = "DELETE FROM thesis_catalog WHERE ths_title=@title";
                        using (MySqlCommand cmd = new MySqlCommand(deleteQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@title", title);
                            cmd.ExecuteNonQuery();
                        }

                        LoadThesisData();
                        MessageBox.Show("Thesis deleted successfully.", "Deleted", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting thesis: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // =======================
        // Add New Thesis
        // =======================
        private void addThesisBtn_Click(object sender, EventArgs e)
        {
            using (Form addForm = new Form())
            {
                addForm.Width = 400;
                addForm.Height = 300;
                addForm.Text = "Add New Thesis";
                addForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                addForm.StartPosition = FormStartPosition.CenterScreen;

                var lblTitle = new Label() { Left = 20, Top = 20, Text = "Title:", AutoSize = true };
                var txtTitle = new TextBox() { Left = 120, Top = 20, Width = 240 };

                var lblAuthor = new Label() { Left = 20, Top = 60, Text = "Author:", AutoSize = true };
                var txtAuthor = new TextBox() { Left = 120, Top = 60, Width = 240 };

                var lblYear = new Label() { Left = 20, Top = 100, Text = "Year:", AutoSize = true };
                var txtYear = new TextBox() { Left = 120, Top = 100, Width = 240 };

                var lblDept = new Label() { Left = 20, Top = 140, Text = "Department:", AutoSize = true };
                var cmbDept = new ComboBox() { Left = 120, Top = 140, Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
                cmbDept.Items.AddRange(new string[] { "IT", "CE", "EE" });
                cmbDept.SelectedIndex = 0;

                var lblAbstract = new Label() { Left = 20, Top = 180, Text = "Abstract:", AutoSize = true };
                var txtAbstract = new TextBox() { Left = 120, Top = 180, Width = 240, Height = 40, Multiline = true };

                var okButton = new Button() { Text = "Save", Left = 120, Width = 80, Top = 230, DialogResult = DialogResult.OK };
                var cancelButton = new Button() { Text = "Cancel", Left = 220, Width = 80, Top = 230, DialogResult = DialogResult.Cancel };

                addForm.Controls.AddRange(new Control[] { lblTitle, txtTitle, lblAuthor, txtAuthor, lblYear, txtYear, lblDept, cmbDept, lblAbstract, txtAbstract, okButton, cancelButton });
                addForm.AcceptButton = okButton;
                addForm.CancelButton = cancelButton;

                if (addForm.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (MySqlConnection conn = new MySqlConnection(connectionString))
                        {
                            conn.Open();
                            string insertQuery = @"INSERT INTO thesis_catalog 
                                                   (ths_title, ths_author, ths_year, ths_status, ths_department, ths_abstract) 
                                                   VALUES (@title, @author,
                                                           @year, 'Available', @department, @abstract)";
                            using (MySqlCommand cmd = new MySqlCommand(insertQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@title", txtTitle.Text);
                                cmd.Parameters.AddWithValue("@author", txtAuthor.Text);
                                cmd.Parameters.AddWithValue("@year", txtYear.Text);
                                cmd.Parameters.AddWithValue("@department", cmbDept.SelectedItem.ToString());
                                cmd.Parameters.AddWithValue("@abstract", txtAbstract.Text);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        LoadThesisData();
                        MessageBox.Show("New thesis added successfully.", "Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error adding thesis: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
