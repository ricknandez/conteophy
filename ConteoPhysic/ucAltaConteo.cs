using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic
{
    public partial class ucAltaConteo : UserControl
    {
        private readonly DataAccess _db;
        private int? _selectedConteoId = null;
        private bool _gridConfigured = false;

        // === Busy ↔ FormMain ===
        public event Action<bool> BusyChanged;
        private bool _isBusyGlobal = false;
        private Panel _loading;

        private enum FormMode { Idle, Crear, Editar }
        private FormMode _mode = FormMode.Idle;

        public ucAltaConteo()
        {
            InitializeComponent();

            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs);

            BuildOverlay();

            Load += async (s, e) => await InitAsync();

            btnNuevo.Click += (s, e) => EnterCreateMode();
            btnCrearGuardar.Click += async (s, e) => await PrimaryActionAsync();
            btnRefrescar.Click += async (s, e) => await RefrescarAsync();
            btnFinalizar.Click += async (s, e) => await FinalizarConteoAsync();

            dgvConteos.SelectionChanged += (s, e) => CargarInputsDeSeleccion();
            dgvConteos.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgvConteos.IsCurrentCellDirty)
                    dgvConteos.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            dgvConteos.CellValueChanged += async (s, e) => await Grid_CellValueChangedAsync(s, e);
            dgvConteos.RowPostPaint += dgvConteos_RowPostPaint;
            dgvConteos.DataBindingComplete += (s, e) => PintarYActualizarBotones();
        }

        // =================== Busy helpers ===================
        private void BuildOverlay()
        {
            if (_loading != null) return;
            _loading = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(80, 255, 255, 255),
                Visible = false
            };
            var pb = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Width = 220,
                Height = 22,
                Anchor = AnchorStyles.None
            };
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.Controls.Add(pb, 0, 0);
            _loading.Controls.Add(layout);
            Controls.Add(_loading);
            _loading.BringToFront();
        }

        private void ShowLoading(bool show)
        {
            if (_loading == null) return;
            _loading.Visible = show;
            if (show) _loading.BringToFront();
            UseWaitCursor = show;
            Application.DoEvents();
        }

        private void ToggleControlsRecursive(Control root, bool enable)
        {
            if (root == null) return;
            if (_loading != null && root == _loading) return;

            foreach (Control c in root.Controls)
            {
                if (_loading != null && c == _loading) continue;
                if (c is DataGridView)
                {
                    c.Enabled = enable;
                }
                else
                {
                    c.Enabled = enable;
                    ToggleControlsRecursive(c, enable);
                }
            }
        }

        private void RaiseBusy(bool busy)
        {
            if (_isBusyGlobal == busy) return;
            _isBusyGlobal = busy;

            if (IsHandleCreated && InvokeRequired)
                BeginInvoke(new Action(() => BusyChanged?.Invoke(busy)));
            else
                BusyChanged?.Invoke(busy);
        }

        private void SetBusy(bool busy)
        {
            try { ShowLoading(busy); } catch { }
            UseWaitCursor = busy;
            ToggleControlsRecursive(this, !busy);
            try { dgvConteos.Enabled = !busy; } catch { }
            RaiseBusy(busy); // notifica a FormMain
        }
        // ====================================================

        private async Task InitAsync()
        {
            SetBusy(true);
            try
            {
                await CargarGridAsync();
                EnterCreateMode();
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task RefrescarAsync()
        {
            SetBusy(true);
            try
            {
                await CargarGridAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo refrescar: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async Task CargarGridAsync()
        {
            var dt = await _db.QueryProcAsync("dbo.usp_Conteos_List");
            if (!_gridConfigured)
            {
                ConfigurarGrid();
                _gridConfigured = true;
            }
            dgvConteos.DataSource = dt;
            dgvConteos.ClearSelection();
            PintarYActualizarBotones();
        }

        private void ConfigurarGrid()
        {
            dgvConteos.AutoGenerateColumns = false;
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

        // ===== UX: modos =====
        private void EnterCreateMode()
        {
            _mode = FormMode.Crear;
            _selectedConteoId = null;
            txtDescripcion.Clear();
         //GGGGG //  chkActivoUI.Checked = false;
            dgvConteos.ClearSelection();
            btnCrearGuardar.Text = "Crear";
            btnFinalizar.Enabled = false;
            PintarYActualizarBotones();

            txtDescripcion.BackColor = lblDescripcionHint.Visible ? Color.MistyRose : SystemColors.Window;

            lblDescripcionHint.Visible = false;

        }

        private void CargarInputsDeSeleccion()
        {
            var rv = dgvConteos.CurrentRow?.DataBoundItem as DataRowView;
            if (rv == null)
            {
                lblDescripcionHint.Visible = false;

                if (_mode != FormMode.Crear)
                {
                    _mode = FormMode.Idle;
                    btnCrearGuardar.Text = "Crear";
                    btnFinalizar.Enabled = false;
                }
                return;
            }

            _selectedConteoId = Convert.ToInt32(rv["ConteoID"]);
            txtDescripcion.Text = rv["Descripcion"]?.ToString() ?? string.Empty;
            chkActivoUI.Checked = rv["Activo"] != DBNull.Value && Convert.ToBoolean(rv["Activo"]);

            bool finalizado = rv["ConteoFechaFin"] != DBNull.Value;

            _mode = FormMode.Editar;
            btnCrearGuardar.Text = "Guardar";
            btnFinalizar.Enabled = !finalizado;

            PintarYActualizarBotones();
        }

        private async Task PrimaryActionAsync()
        {
            switch (_mode)
            {
                case FormMode.Crear:
                    await CrearConteoAsync();
                    break;
                case FormMode.Editar:
                    await GuardarCambiosAsync();
                    break;
                default:
                    await CrearConteoAsync();
                    break;
            }
        }

        // ===== Crear SIN fechas; activar (opcional) después desde C#
        private async Task<bool> DescripcionExisteAsync(string desc, int? excludeId = null)
        {
            var dt = await _db.QueryAsync(
                "SELECT TOP 1 ConteoID FROM dbo.GPI_Conteos WHERE Descripcion=@d",
                new SqlParameter("@d", desc ?? string.Empty)
            );
            if (dt.Rows.Count == 0) return false;
            int id = Convert.ToInt32(dt.Rows[0]["ConteoID"]);
            return excludeId == null || id != excludeId.Value;
        }

        private async Task CrearConteoAsync()
        {
            SetBusy(true);
            try
            {
                dgvConteos.ClearSelection();
                var desc = (txtDescripcion.Text ?? string.Empty).Trim();

                // 1) Obligatorio
                if (string.IsNullOrWhiteSpace(desc))
                {
                    lblDescripcionHint.Visible = true;
                    txtDescripcion.Focus();
                    return;
                }
                lblDescripcionHint.Visible = false;

                // 2) Antiduplicados (bloquea)
                if (await DescripcionExisteAsync(desc))
                {
                    MessageBox.Show("Ya existe un conteo con esa descripción. Cambia la descripción.",
                        "Descripción duplicada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtDescripcion.Focus();
                    return;
                }

                // 3) SP creación (sin fechas, inactivo por defecto)
                var newIdObj = await _db.ScalarProcAsync(
                    "dbo.usp_Conteos_Crear",
                    new SqlParameter("@Descripcion", SqlDbType.VarChar, 200) { Value = desc },
                    new SqlParameter("@Activo", SqlDbType.Bit) { Value = 0 }
                );
                int newId = Convert.ToInt32(newIdObj);

                await CargarGridAsync();
                ReselectById(newId);

                // Activación opcional (si usuario marcó Activo antes de crear)
                if (chkActivoUI.Checked)
                    await EnsureActivationStateAsync(newId, activate: true);

                _mode = FormMode.Editar;
                btnCrearGuardar.Text = "Guardar";
                btnFinalizar.Enabled = true;

                MessageBox.Show("Conteo creado (sin fechas). Actívalo para comenzar.", "OK",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al crear conteo: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }


        private async Task GuardarCambiosAsync()
        {
            if (_selectedConteoId == null)
            {
                MessageBox.Show("Selecciona un conteo.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetBusy(true);
            try
            {
                var desc = (txtDescripcion.Text ?? string.Empty).Trim();

                // 1) Obligatorio
                if (string.IsNullOrWhiteSpace(desc))
                {
                    lblDescripcionHint.Visible = true;
                    txtDescripcion.Focus();
                    return;
                }
                lblDescripcionHint.Visible = false;

                // 2) Antiduplicados (excluyendo el mismo id)
                if (await DescripcionExisteAsync(desc, _selectedConteoId))
                {
                    MessageBox.Show("Ya existe un conteo con esa descripción. Cambia la descripción.",
                        "Descripción duplicada", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtDescripcion.Focus();
                    return;
                }

                // 3) SP Update (respetando tus SP)
                await _db.ExecProcAsync("dbo.usp_Conteos_Update",
                    new SqlParameter("@ConteoID", SqlDbType.Int) { Value = _selectedConteoId.Value },
                    new SqlParameter("@Descripcion", SqlDbType.VarChar, 200) { Value = desc }
                );

                // 4) Estado Activo (usa EnsureActivationStateAsync)
                await EnsureActivationStateAsync(_selectedConteoId.Value, activate: chkActivoUI.Checked);

                await CargarGridAsync();
                ReselectById(_selectedConteoId.Value);

                MessageBox.Show("Cambios guardados.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }


        private static bool EsSinInicio(object v)
        {
            if (v == null || v == DBNull.Value) return true;
            if (v is DateTime dt) return dt <= new DateTime(1901, 1, 1);
            return false;
        }

        private async Task FinalizarConteoAsync()
        {
            if (_selectedConteoId == null)
            {
                MessageBox.Show("Selecciona un conteo para finalizar.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetBusy(true);
            try
            {
                var dt = await _db.QueryAsync(
                    "SELECT ConteoFechaInicio, ConteoFechaFin FROM dbo.GPI_Conteos WHERE ConteoID=@ID",
                    new SqlParameter("@ID", _selectedConteoId.Value)
                );
                if (dt.Rows.Count == 0)
                {
                    MessageBox.Show("El conteo no existe.", "Aviso",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var row = dt.Rows[0];
                if (EsSinInicio(row["ConteoFechaInicio"]))
                {
                    MessageBox.Show("No puedes finalizar un conteo sin Fecha de Inicio.\nPrimero actívalo para comenzar.",
                        "Operación no válida", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                await _db.ExecProcAsync("dbo.usp_Conteos_Finalizar",
                    new SqlParameter("@ConteoID", SqlDbType.Int) { Value = _selectedConteoId.Value });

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
            finally
            {
                SetBusy(false);
            }
        }

        // ===== Activar / Desactivar desde C# (respetando tus SPs y reglas de fechas)
        private async Task EnsureActivationStateAsync(int conteoId, bool activate)
        {
            var dt = await _db.QueryAsync(
                "SELECT ConteoFechaInicio, ConteoFechaFin, Activo FROM dbo.GPI_Conteos WHERE ConteoID=@ID",
                new SqlParameter("@ID", conteoId));
            if (dt.Rows.Count == 0) return;

            var row = dt.Rows[0];
            bool isFinalizado = row["ConteoFechaFin"] != DBNull.Value;
            bool hasInicio = !EsSinInicio(row["ConteoFechaInicio"]);

            if (activate)
            {
                bool reiniciar = false;

                if (isFinalizado)
                {
                    var r = MessageBox.Show(
                        "Este conteo ya fue finalizado.\n¿Deseas re-activarlo? Se limpiará la fecha de fin, conservando la fecha de inicio.",
                        "Re-activar conteo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r == DialogResult.Yes) reiniciar = true; else return;
                }

                if (reiniciar)
                {
                    // conservar Inicio, limpiar Fin, activar y desactivar otros
                    await _db.ExecAsync(@"
                        BEGIN TRAN;
                          UPDATE dbo.GPI_Conteos SET Activo=0 WHERE ConteoID<>@ID AND Activo=1;
                          UPDATE dbo.GPI_Conteos
                             SET Activo=1, ConteoFechaFin=NULL
                           WHERE ConteoID=@ID;
                        COMMIT TRAN;",
                        new SqlParameter("@ID", conteoId));
                }
                else if (!hasInicio) // activar por primera vez: fijar Inicio
                {
                    await _db.ExecAsync(@"
                        BEGIN TRAN;
                          UPDATE dbo.GPI_Conteos SET Activo=0 WHERE ConteoID<>@ID AND Activo=1;
                          UPDATE dbo.GPI_Conteos
                             SET Activo=1, ConteoFechaInicio=GETDATE()
                           WHERE ConteoID=@ID;
                        COMMIT TRAN;",
                        new SqlParameter("@ID", conteoId));
                }
                else // ya tenía Inicio y no estaba finalizado
                {
                    await _db.ExecAsync(@"
                        BEGIN TRAN;
                          UPDATE dbo.GPI_Conteos SET Activo=0 WHERE ConteoID<>@ID AND Activo=1;
                          UPDATE dbo.GPI_Conteos SET Activo=1 WHERE ConteoID=@ID;
                        COMMIT TRAN;",
                        new SqlParameter("@ID", conteoId));
                }
            }
            else
            {
                await _db.ExecAsync("UPDATE dbo.GPI_Conteos SET Activo=0 WHERE ConteoID=@ID",
                    new SqlParameter("@ID", conteoId));
            }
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
            bool activar = Convert.ToBoolean(row.Cells["Activo"].Value ?? false);

            SetBusy(true);
            try
            {
                await EnsureActivationStateAsync(conteoId, activar);
                await CargarGridAsync();
                ReselectById(conteoId);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo actualizar 'Activo': " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                await CargarGridAsync();
            }
            finally
            {
                SetBusy(false);
            }
        }

        // ===== Visual
        private void dgvConteos_RowPostPaint(object sender, DataGridViewRowPostPaintEventArgs e)
        {
            var row = dgvConteos.Rows[e.RowIndex];
            if (row.DataBoundItem is DataRowView rv)
            {
                bool activo = rv["Activo"] != DBNull.Value && Convert.ToBoolean(rv["Activo"]);
                if (activo)
                {
                    using (var brush = new SolidBrush(Color.Green))
                    {
                        var rect = new Rectangle(e.RowBounds.Left, e.RowBounds.Top, 4, e.RowBounds.Height);
                        e.Graphics.FillRectangle(brush, rect);
                    }
                }
            }
        }

        private void PintarYActualizarBotones()
        {
            foreach (DataGridViewRow r in dgvConteos.Rows)
            {
                bool activo = r.Cells["Activo"].Value != DBNull.Value && Convert.ToBoolean(r.Cells["Activo"].Value);
                bool finalizado = r.Cells["ConteoFechaFin"].Value != DBNull.Value;

                if (finalizado)
                    r.DefaultCellStyle.BackColor = Color.Gainsboro;
                else if (activo)
                    r.DefaultCellStyle.BackColor = Color.Honeydew; //Honeydew
                else
                    r.DefaultCellStyle.BackColor = Color.White;
            }

            bool canFinalize = false;
            if (dgvConteos.CurrentRow?.DataBoundItem is DataRowView rv)
            {
                bool sinFin = rv["ConteoFechaFin"] == DBNull.Value;
                bool conInicio = !EsSinInicio(rv["ConteoFechaInicio"]);
                canFinalize = sinFin && conInicio;
            }
            btnFinalizar.Enabled = canFinalize;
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
