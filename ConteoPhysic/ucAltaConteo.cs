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

        public ucAltaConteo()
        {
            InitializeComponent();

            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs);

            // Eventos
            Load += async (s, e) => await InitAsync();

            btnRefrescar.Click += async (s, e) => await CargarGridAsync();
            btnGuardarCambios.Click += async (s, e) => await GuardarCambiosAsync();
            btnCrear.Click += async (s, e) => await CrearConteoAsync();
            btnFinalizar.Click += async (s, e) => await FinalizarConteoAsync();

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
            await CargarGridAsync();
            LimpiarInputs();
        }

        private async Task CargarGridAsync()
        {
            // Si quieres mantener tu SP listo:
            var dt = await _db.QueryAsync("EXEC usp_Conteos_List");

            if (!_gridConfigured)
            {
                ConfigurarGrid(dt);
                _gridConfigured = true;
            }
            dgvConteos.DataSource = dt;
        }

        private void ConfigurarGrid(DataTable dt)
        {
            dgvConteos.Columns.Clear();

            dgvConteos.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "ConteoID",
                DataPropertyName = "ConteoID",
                ReadOnly = true,
                Width = 80,
                Name = "ConteoID"
            });

            dgvConteos.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Inicio",
                DataPropertyName = "ConteoFechaInicio",
                ReadOnly = true,
                Width = 160,
                Name = "ConteoFechaInicio",
                DefaultCellStyle = { Format = "yyyy-MM-dd HH:mm" }
            });

            dgvConteos.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Fin",
                DataPropertyName = "ConteoFechaFin",
                ReadOnly = true,
                Width = 160,
                Name = "ConteoFechaFin",
                DefaultCellStyle = { Format = "yyyy-MM-dd HH:mm" }
            });

            dgvConteos.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Descripción",
                DataPropertyName = "Descripcion",
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                Name = "Descripcion"
            });

            dgvConteos.Columns.Add(new DataGridViewCheckBoxColumn
            {
                HeaderText = "Activo",
                DataPropertyName = "Activo",
                ThreeState = false,
                Width = 70,
                Name = "Activo"
            });
        }

        // --- NUEVO FLUJO ---

        // 1) Crear conteo: FechaInicio = NOW, FechaFin = NULL, Activo = (chk)
        private async Task CrearConteoAsync()
        {
            try
            {
                var desc = string.IsNullOrWhiteSpace(txtDescripcion.Text)
                    ? $"Conteo {DateTime.Now:yyyy-MM-dd HH:mm}"
                    : txtDescripcion.Text;

                // dbo.usp_Conteos_Crear  -> SELECT ConteoID al final
                var newIdObj = await _db.ScalarProcAsync(
                    "dbo.usp_Conteos_Crear",
                    new SqlParameter("@Descripcion", SqlDbType.VarChar, 200) { Value = desc },
                    new SqlParameter("@Activar", SqlDbType.Bit) { Value = chkActivoUI.Checked ? 1 : 0 }
                );

                int newId = Convert.ToInt32(newIdObj);

                await CargarGridAsync();
                ReselectById(newId);
                MessageBox.Show("Conteo creado con fecha de inicio.", "OK",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear conteo: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }



        // 2) Finalizar conteo: FechaFin = NOW (y opcionalmente Activo = 0)
        private async Task FinalizarConteoAsync()
        {
            if (_selectedConteoId == null)
            {
                MessageBox.Show("Selecciona un conteo para finalizar.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                await _db.ExecProcAsync(
                    "dbo.usp_Conteos_Finalizar",
                    new SqlParameter("@ConteoID", SqlDbType.Int) { Value = _selectedConteoId.Value }
                );

                await CargarGridAsync();
                ReselectById(_selectedConteoId.Value);
                MessageBox.Show("Conteo finalizado (fecha fin registrada).", "OK",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al finalizar: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        // 3) Guardar cambios (solo Descripción/Activo del seleccionado)
        private async Task GuardarCambiosAsync()
        {
            if (_selectedConteoId == null)
            {
                MessageBox.Show("Selecciona un conteo.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                await _db.ExecAsync(
                    "EXEC usp_Conteos_Update @ConteoID,@ConteoFechaInicio,@ConteoFechaFin,@Descripcion,@Activo",
                    new SqlParameter("@ConteoID", _selectedConteoId.Value),
                    // No alteramos fechas desde UI: mandamos los valores actuales que muestra la fila
                    new SqlParameter("@ConteoFechaInicio", ParseDate(lblInicioVal.Text)),
                    new SqlParameter("@ConteoFechaFin", string.IsNullOrWhiteSpace(lblFinVal.Text) || lblFinVal.Text == "-" ? (object)DBNull.Value : ParseDate(lblFinVal.Text)),
                    new SqlParameter("@Descripcion", txtDescripcion.Text),
                    new SqlParameter("@Activo", chkActivoUI.Checked ? 1 : 0)
                );

                await CargarGridAsync();
                ReselectById(_selectedConteoId.Value);
                MessageBox.Show("Cambios guardados.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar cambios: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DateTime ParseDate(string s)
        {
            // Intenta DateTime.Parse con seguridad
            if (DateTime.TryParse(s, out var dt)) return dt;
            return DateTime.Now; // fallback; no debería pasar si viene del grid
        }

        // --- Selección/grid ---

        private void CargarInputsDeSeleccion()
        {
            if (dgvConteos.CurrentRow == null || dgvConteos.CurrentRow.DataBoundItem == null)
            {
                LimpiarInputs();
                return;
            }

            var rowView = dgvConteos.CurrentRow.DataBoundItem as DataRowView;
            if (rowView == null) { LimpiarInputs(); return; }

            _selectedConteoId = Convert.ToInt32(rowView["ConteoID"]);
            lblId.Text = $"ID: {_selectedConteoId}";

            lblInicioVal.Text = rowView["ConteoFechaInicio"] == DBNull.Value ? "-" : Convert.ToDateTime(rowView["ConteoFechaInicio"]).ToString("yyyy-MM-dd HH:mm");
            lblFinVal.Text = rowView["ConteoFechaFin"] == DBNull.Value ? "-" : Convert.ToDateTime(rowView["ConteoFechaFin"]).ToString("yyyy-MM-dd HH:mm");

            txtDescripcion.Text = rowView["Descripcion"]?.ToString() ?? string.Empty;
            chkActivoUI.Checked = rowView["Activo"] != DBNull.Value && Convert.ToBoolean(rowView["Activo"]);
        }

        private void LimpiarInputs()
        {
            _selectedConteoId = null;
            lblId.Text = "ID: (nuevo)";
            txtDescripcion.Clear();
            chkActivoUI.Checked = false;
            lblInicioVal.Text = "-";
            lblFinVal.Text = "-";
            dgvConteos.ClearSelection();
        }

        private async Task Grid_CellValueChangedAsync(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var col = dgvConteos.Columns[e.ColumnIndex];
            if (col == null || !string.Equals(col.Name, "Activo", StringComparison.OrdinalIgnoreCase))
                return;

            var row = dgvConteos.Rows[e.RowIndex];
            var rv = row.DataBoundItem as DataRowView;
            if (rv == null) return;

            int conteoId = Convert.ToInt32(rv["ConteoID"]);
            bool nuevoValor = Convert.ToBoolean(row.Cells["Activo"].Value ?? false);

            try
            {
                await _db.ExecProcAsync(
                    "dbo.usp_Conteos_SetActivo",
                    new SqlParameter("@ConteoID", SqlDbType.Int) { Value = conteoId },
                    new SqlParameter("@Activo", SqlDbType.Bit) { Value = nuevoValor ? 1 : 0 }
                );

                await CargarGridAsync();
                ReselectById(conteoId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo actualizar 'Activo': " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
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
