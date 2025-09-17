using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic 
{
    public partial class ucAltaConteo : UserControl
    {
        private readonly DataAccess _db;

        private int? _selectedConteoId = null;
        private bool _gridConfigured = false;

        private readonly TextBox txtDescripcion = new TextBox() { Width = 260 };
        private readonly DateTimePicker dtpInicio = new DateTimePicker();
        private readonly DateTimePicker dtpFin = new DateTimePicker();
        private readonly CheckBox chkActivo = new CheckBox() { Text = "Activo", AutoSize = true };
        private readonly Button btnGuardar = new Button() { Text = "Guardar" };
        private readonly Button btnNuevo = new Button() { Text = "Nuevo" };
        private readonly Button btnRefrescar = new Button() { Text = "Refrescar" };
        private readonly Label lblId = new Label() { AutoSize = true, Padding = new Padding(8, 10, 0, 0), Text = "ID: (nuevo)" };

        private readonly DataGridView dgvConteos = new DataGridView()
        {
            Dock = DockStyle.Fill,
            ReadOnly = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false
        };

        public ucAltaConteo()
        {
            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs); 

            var barra = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 84,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8)
            };

            barra.Controls.Add(new Label { Text = "Descripción:", AutoSize = true, Padding = new Padding(0, 10, 8, 0) });
            barra.Controls.Add(txtDescripcion);

            barra.Controls.Add(new Label { Text = "Inicio:", AutoSize = true, Padding = new Padding(16, 10, 8, 0) });
            barra.Controls.Add(dtpInicio);

            barra.Controls.Add(new Label { Text = "Fin:", AutoSize = true, Padding = new Padding(16, 10, 8, 0) });
            barra.Controls.Add(dtpFin);

            barra.Controls.Add(chkActivo);
            barra.Controls.Add(btnGuardar);
            barra.Controls.Add(btnNuevo);
            barra.Controls.Add(btnRefrescar);
            barra.Controls.Add(lblId);

            Controls.Add(dgvConteos);
            Controls.Add(barra);

            // Eventos
            Load += async (s, e) => await InitAsync();
            btnGuardar.Click += async (s, e) => await GuardarAsync();
            btnRefrescar.Click += async (s, e) => await CargarGridAsync();
            btnNuevo.Click += (s, e) => LimpiarInputs();

            dgvConteos.SelectionChanged += (s, e) => CargarInputsDeSeleccion();
            dgvConteos.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgvConteos.IsCurrentCellDirty)
                    dgvConteos.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            dgvConteos.CellValueChanged += async (s, e) => await Grid_CellValueChangedAsync(s, e);
        }

        private async Task InitAsync()
        {
            dtpInicio.Value = DateTime.Now;
            dtpFin.Value = DateTime.Now;
            await CargarGridAsync();
        }

        private async Task CargarGridAsync()
        {
            string sql = @"SELECT ConteoID, ConteoFechaInicio, ConteoFechaFin, Descripcion, Activo
                           FROM GPI_Conteos
                           ORDER BY ConteoID DESC;";
            var dt = await _db.QueryAsync(sql);

            if (!_gridConfigured)
            {
                ConfigurarGrid(dt);
                _gridConfigured = true;
            }

           // dgvConteos.DataSource = dt;
            dgvConteos.DataSource = await _db.QueryAsync("EXEC usp_Conteos_List");

        }

        private void ConfigurarGrid(DataTable dt)
        {
            dgvConteos.Columns.Clear();

            var colId = new DataGridViewTextBoxColumn
            {
                HeaderText = "ConteoID",
                DataPropertyName = "ConteoID",
                ReadOnly = true,
                Width = 80,
                Name = "ConteoID"
            };
            dgvConteos.Columns.Add(colId);

            var colIni = new DataGridViewTextBoxColumn
            {
                HeaderText = "Inicio",
                DataPropertyName = "ConteoFechaInicio",
                ReadOnly = true,
                Width = 140,
                Name = "ConteoFechaInicio",
                DefaultCellStyle = { Format = "yyyy-MM-dd HH:mm" }
            };
            dgvConteos.Columns.Add(colIni);

            var colFin = new DataGridViewTextBoxColumn
            {
                HeaderText = "Fin",
                DataPropertyName = "ConteoFechaFin",
                ReadOnly = true,
                Width = 140,
                Name = "ConteoFechaFin",
                DefaultCellStyle = { Format = "yyyy-MM-dd HH:mm" }
            };
            dgvConteos.Columns.Add(colFin);

            var colDesc = new DataGridViewTextBoxColumn
            {
                HeaderText = "Descripción",
                DataPropertyName = "Descripcion",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                Name = "Descripcion"
            };
            dgvConteos.Columns.Add(colDesc);

            var colActivo = new DataGridViewCheckBoxColumn
            {
                HeaderText = "Activo",
                DataPropertyName = "Activo",
                ThreeState = false,
                Width = 70,
                Name = "Activo"
            };
            dgvConteos.Columns.Add(colActivo);
        }

        private async Task GuardarAsync()
        {
            try
            {
                if (dtpFin.Value < dtpInicio.Value)
                {
                    MessageBox.Show("La fecha Fin no puede ser menor que Inicio.", "Validación", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (_selectedConteoId == null)
                {
                    var newIdObj = await _db.ScalarAsync(
                      "EXEC usp_Conteos_Insert @ConteoFechaInicio,@ConteoFechaFin,@Descripcion,@Activo",
                      new SqlParameter("@ConteoFechaInicio", dtpInicio.Value),
                      new SqlParameter("@ConteoFechaFin", dtpFin.Value),
                      new SqlParameter("@Descripcion", txtDescripcion.Text),
                      new SqlParameter("@Activo", chkActivo.Checked ? 1 : 0)
                    );



                    // Opcional: podrías usar el newId si quisieras re-seleccionar
                    // int newId = Convert.ToInt32(newIdObj);

                    await CargarGridAsync();
                    LimpiarInputs(); 
                    MessageBox.Show("Conteo creado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // UPDATE
                    await _db.ExecAsync(
                        "EXEC usp_Conteos_Update @ConteoID,@ConteoFechaInicio,@ConteoFechaFin,@Descripcion,@Activo",
                        new SqlParameter("@ConteoID", _selectedConteoId.Value),
                        new SqlParameter("@ConteoFechaInicio", dtpInicio.Value),
                        new SqlParameter("@ConteoFechaFin", dtpFin.Value),
                        new SqlParameter("@Descripcion", txtDescripcion.Text),
                        new SqlParameter("@Activo", chkActivo.Checked ? 1 : 0)
                      );



                    await CargarGridAsync();
                    LimpiarInputs(); 
                    MessageBox.Show("Conteo actualizado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CargarInputsDeSeleccion()
        {
            if (dgvConteos.CurrentRow == null || dgvConteos.CurrentRow.DataBoundItem == null)
                return;

            var rowView = dgvConteos.CurrentRow.DataBoundItem as DataRowView;
            if (rowView == null) return;

            try
            {
                _selectedConteoId = Convert.ToInt32(rowView["ConteoID"]);
                lblId.Text = $"ID: {_selectedConteoId}";

                if (rowView["ConteoFechaInicio"] != DBNull.Value)
                    dtpInicio.Value = Convert.ToDateTime(rowView["ConteoFechaInicio"]);
                if (rowView["ConteoFechaFin"] != DBNull.Value)
                    dtpFin.Value = Convert.ToDateTime(rowView["ConteoFechaFin"]);

                txtDescripcion.Text = rowView["Descripcion"]?.ToString() ?? string.Empty;

                if (rowView["Activo"] != DBNull.Value)
                    chkActivo.Checked = Convert.ToBoolean(rowView["Activo"]);
                else
                    chkActivo.Checked = false;
            }
            catch
            {


            }
        }

        private void LimpiarInputs()
        {
            _selectedConteoId = null;
            lblId.Text = "ID: (nuevo)";
            txtDescripcion.Clear();
            chkActivo.Checked = false;
            dtpInicio.Value = DateTime.Now;
            dtpFin.Value = DateTime.Now;

            dgvConteos.ClearSelection();
        }

        private async Task Grid_CellValueChangedAsync(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var col = dgvConteos.Columns[e.ColumnIndex];
            if (col == null || !string.Equals(col.Name, "Activo", StringComparison.OrdinalIgnoreCase))
                return;

            var row = dgvConteos.Rows[e.RowIndex];
            var rowView = row.DataBoundItem as DataRowView;
            if (rowView == null) return;

            int conteoId = Convert.ToInt32(rowView["ConteoID"]);
            bool nuevoValor = Convert.ToBoolean(row.Cells["Activo"].Value ?? false);

            try
            {
                if (nuevoValor)
                {
                   
                    await _db.ExecAsync("EXEC usp_Conteos_SetActivo @ConteoID,@Activo",
                      new SqlParameter("@ConteoID", conteoId),
                      new SqlParameter("@Activo", nuevoValor ? 1 : 0)
                    );
                }
                else
                {
                    await _db.ExecAsync("EXEC usp_Conteos_SetActivo @ConteoID,@Activo",
                      new SqlParameter("@ConteoID", conteoId),
                      new SqlParameter("@Activo", nuevoValor ? 1 : 0)
                    );
                }

                int idToReselect = conteoId;
                await CargarGridAsync();
                ReselectById(idToReselect);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo actualizar el estado Activo: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                await CargarGridAsync();
            }
        }

        private void ReselectById(int conteoId)
        {
            foreach (DataGridViewRow r in dgvConteos.Rows)
            {
                var rv = r.DataBoundItem as DataRowView;
                if (rv == null) continue;
                if (Convert.ToInt32(rv["ConteoID"]) == conteoId)
                {
                    r.Selected = true;
                    dgvConteos.CurrentCell = r.Cells[0];
                    break;
                }
            }
        }
    }
}
