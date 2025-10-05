using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace AdminThesisCatalog
{
    public partial class Form2 : Form
    {
        private string connectionString = "server=localhost;user id=root;password=;database=thesis_catalogdb";

        public Form2()
        {
            InitializeComponent();
            LoadData();           // Load data first
            AddActionButtons();   // Then add buttons
            FormatDataGridView();
            LoadComboBoxFilter();

            // Event for custom button colors
            dataGridView1.CellPainting += DataGridView1_CellPainting;
        }

        // ============================
        // Load borrow_requests table
        // ============================
        private void LoadData()
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT request_id, student_name, thesis_title, request_date, status FROM borrow_requests";
                    MySqlDataAdapter adapter = new MySqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dataGridView1.DataSource = dt;

                    // Remove empty new row
                    dataGridView1.AllowUserToAddRows = false;

                    // Disable buttons based on status
                    foreach (DataGridViewRow row in dataGridView1.Rows)
                    {
                        string status = row.Cells["status"].Value?.ToString();
                        if (status == "Approved")
                        {
                            DisableActionButtonsForRow(row.Index, false); // return enabled
                        }
                        else if (status == "Rejected" || status == "Complete" || status == "Returned")
                        {
                            DisableActionButtonsForRow(row.Index, true); // all disabled
                        }
                        else // Pending
                        {
                            DisableActionButtonsForRow(row.Index, true); // return disabled
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading data: " + ex.Message);
            }
        }

        // ============================
        // Format DataGridView
        // ============================
        private void FormatDataGridView()
        {
            dataGridView1.EnableHeadersVisualStyles = false;
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.Navy;
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            dataGridView1.RowsDefaultCellStyle.BackColor = Color.White;
            dataGridView1.AlternatingRowsDefaultCellStyle.BackColor = Color.LightGray;
            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Status color coding
            dataGridView1.CellFormatting += (s, e) =>
            {
                if (dataGridView1.Columns[e.ColumnIndex].Name == "status" && e.Value != null)
                {
                    string status = e.Value.ToString();
                    switch (status)
                    {
                        case "Pending": e.CellStyle.BackColor = Color.LightYellow; break;
                        case "Approved": e.CellStyle.BackColor = Color.LightGreen; break;
                        case "Rejected": e.CellStyle.BackColor = Color.LightCoral; break;
                        case "Returned": e.CellStyle.BackColor = Color.Khaki; break;
                        case "Complete": e.CellStyle.BackColor = Color.LightGray; break;
                    }
                }
            };
        }

        // ============================
        // Add Accept / Reject / Return buttons (unbound)
        // ============================
        private void AddActionButtons()
        {
            if (!dataGridView1.Columns.Contains("Accept"))
            {
                DataGridViewButtonColumn acceptBtn = new DataGridViewButtonColumn
                {
                    HeaderText = "Accept",
                    Text = "Accept",
                    Name = "Accept",
                    UseColumnTextForButtonValue = true,
                    FlatStyle = FlatStyle.Flat
                };
                dataGridView1.Columns.Add(acceptBtn);
            }

            if (!dataGridView1.Columns.Contains("Reject"))
            {
                DataGridViewButtonColumn rejectBtn = new DataGridViewButtonColumn
                {
                    HeaderText = "Reject",
                    Text = "Reject",
                    Name = "Reject",
                    UseColumnTextForButtonValue = true,
                    FlatStyle = FlatStyle.Flat
                };
                dataGridView1.Columns.Add(rejectBtn);
            }

            if (!dataGridView1.Columns.Contains("Return"))
            {
                DataGridViewButtonColumn returnBtn = new DataGridViewButtonColumn
                {
                    HeaderText = "Return",
                    Text = "Return",
                    Name = "Return",
                    UseColumnTextForButtonValue = true,
                    FlatStyle = FlatStyle.Flat
                };
                dataGridView1.Columns.Add(returnBtn);
            }

            dataGridView1.CellClick += DataGridView1_CellClick;
        }

        // ============================
        // Custom button colors
        // ============================
        private void DataGridView1_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string colName = dataGridView1.Columns[e.ColumnIndex].Name;
            if (colName == "Accept" || colName == "Reject" || colName == "Return")
            {
                e.PaintBackground(e.ClipBounds, true);

                Color backColor = Color.Gray;
                string text = "";

                if (colName == "Accept") { backColor = Color.Green; text = "Accept"; }
                else if (colName == "Reject") { backColor = Color.Red; text = "Reject"; }
                else if (colName == "Return") { backColor = Color.Gold; text = "Return"; }

                if (dataGridView1.Rows[e.RowIndex].Cells[colName].ReadOnly)
                    backColor = Color.LightGray;

                Rectangle rect = e.CellBounds;
                rect.Inflate(-2, -2);
                using (Brush brush = new SolidBrush(backColor))
                    e.Graphics.FillRectangle(brush, rect);

                TextRenderer.DrawText(e.Graphics, text,
                    e.CellStyle.Font, rect, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                e.Handled = true;
            }
        }

        // ============================
        // Handle Accept / Reject / Return clicks
        // ============================
        private void DataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            string requestId = dataGridView1.Rows[e.RowIndex].Cells["request_id"].Value.ToString();
            string currentStatus = dataGridView1.Rows[e.RowIndex].Cells["status"].Value.ToString();
            string thesisTitle = dataGridView1.Rows[e.RowIndex].Cells["thesis_title"].Value.ToString();

            string colName = dataGridView1.Columns[e.ColumnIndex].Name;

            if (colName == "Accept")
            {
                if (currentStatus != "Pending") { MessageBox.Show("This request cannot be approved again."); return; }
                if (IsThesisAvailable(thesisTitle))
                {
                    UpdateStatus(requestId, "Approved");
                    DisableActionButtonsForRow(e.RowIndex, false);
                    MessageBox.Show("Request approved. Thesis is now borrowed.");
                }
                else { MessageBox.Show("This thesis is already borrowed."); }
            }
            else if (colName == "Reject")
            {
                if (currentStatus != "Pending") { MessageBox.Show("This request cannot be rejected again."); return; }
                UpdateStatus(requestId, "Rejected");
                DisableActionButtonsForRow(e.RowIndex, true);
                MessageBox.Show("Request rejected.");
            }
            else if (colName == "Return")
            {
                if (currentStatus != "Approved") { MessageBox.Show("Only approved requests can be returned."); return; }
                UpdateStatus(requestId, "Complete");
                DisableActionButtonsForRow(e.RowIndex, true);
                MessageBox.Show("Thesis returned. Request completed.");
            }
        }

        private void UpdateStatus(string requestId, string newStatus)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "UPDATE borrow_requests SET status=@status WHERE request_id=@id";
                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", newStatus);
                        cmd.Parameters.AddWithValue("@id", requestId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Error updating status: " + ex.Message); }
        }

        private bool IsThesisAvailable(string thesisTitle)
        {
            try
            {
                using (MySqlConnection conn = new MySqlConnection(connectionString))
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM borrow_requests WHERE thesis_title=@title AND status='Approved'";
                    using (MySqlCommand cmd = new MySqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@title", thesisTitle);
                        int count = Convert.ToInt32(cmd.ExecuteScalar());
                        return count == 0;
                    }
                }
            }
            catch { return false; }
        }

        private void DisableActionButtonsForRow(int rowIndex, bool disableReturn)
        {
            if (dataGridView1.Columns.Contains("Accept"))
                dataGridView1.Rows[rowIndex].Cells["Accept"].ReadOnly = true;
            if (dataGridView1.Columns.Contains("Reject"))
                dataGridView1.Rows[rowIndex].Cells["Reject"].ReadOnly = true;
            if (dataGridView1.Columns.Contains("Return"))
                dataGridView1.Rows[rowIndex].Cells["Return"].ReadOnly = disableReturn;
        }

        private void LoadComboBoxFilter()
        {
            comboBox1.Items.Clear();
            comboBox1.Items.Add("All");
            comboBox1.Items.Add("Pending");
            comboBox1.Items.Add("Approved");
            comboBox1.Items.Add("Rejected");
            comboBox1.Items.Add("Returned");
            comboBox1.Items.Add("Complete");
            comboBox1.SelectedIndex = 0;
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (dataGridView1.DataSource is DataTable dt)
            {
                string status = comboBox1.SelectedItem?.ToString();
                dt.DefaultView.RowFilter = status == "All" ? "" : $"status = '{status}'";
            }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) { MessageBox.Show("Dashboard clicked!"); }
        private void linkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Hide the current form
            this.Hide();

            // Create and show Form3
            using (Form3 form3 = new Form3())
            {
                // Make Form3 modal so user must close it before returning
                form3.ShowDialog();
            }

            // When Form3 closes, show Form2 again
            this.Show();
        }


        private void linkLabel3_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) { MessageBox.Show("Requests clicked!"); }
        private void linkLabel4_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) { MessageBox.Show("Logout clicked!"); }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
