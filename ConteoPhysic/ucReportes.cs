using ClosedXML.Excel;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic
{
    public partial class ucReportes : UserControl
    {
        private readonly DataAccess _db;
        private bool _isInitializing = false;

        // === Estado ===
        private int _genRequestCounter = 0;
        private bool _isGenerating = false;

        // === Busy ↔ FormMain ===
        public event Action<bool> BusyChanged;
        private bool _isBusyGlobal = false;
        private Panel _loading;

        public ucReportes()
        {
            InitializeComponent();

            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs);

            BuildOverlay();

            Load += async (s, e) => await InitAsync();
            btnGenerar.Click += async (s, e) => await GenerarAsync();
            btnRefrescar.Click += async (s, e) => await RefrescarUIAsync();

            dgv.DataBindingComplete += (s, e) => ColorizeRows();
        }

        // =================== Busy helpers ===================

        private bool _isExporting = false;

        private void btnExportar_Click(object sender, EventArgs e)
        {
            if (_isExporting) return;

            try
            {
                _isExporting = true;
                btnExportar.Enabled = false;
                ExportarExcel();
            }
            finally
            {
                btnExportar.Enabled = true;
                _isExporting = false;
            }
        }

        private void BuildOverlay()
        {
            if (_loading != null) return;
            _loading = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(160, 255, 255, 255),
                Visible = false
            };
            var pb = new ProgressBar
            {
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Width = 200,
                Height = 24,
                Anchor = AnchorStyles.None
            };
            var lbl = new Label
            {
                Text = "Procesando...",
                AutoSize = true,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Anchor = AnchorStyles.None
            };
            var inner = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            inner.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            inner.Controls.Add(pb, 0, 0);
            inner.Controls.Add(lbl, 0, 1);
            inner.Padding = new Padding(0, 0, 0, 60);
            inner.Anchor = AnchorStyles.None;

            _loading.Controls.Add(inner);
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
            try { dgv.Enabled = !busy; } catch { }
            RaiseBusy(busy); // notifica a FormMain
        }

        private async Task<DataTable> GetFisicoByConteoAsync(int conteoId)
        {
            // Parseo seguro de Cantidad (igual que tus SP),
            // agrupado por Item/Lote/Almacen/Localidad
            string sql = @"
        SELECT
          @ConteoID AS ConteoID,
          UPPER(LTRIM(RTRIM(Item)))      AS Item,
          UPPER(LTRIM(RTRIM(Lote)))      AS Lote,
          UPPER(LTRIM(RTRIM(Almacen)))   AS Almacen,
          UPPER(LTRIM(RTRIM(Localidad))) AS Localidad,
          CAST(SUM(
            CASE
              WHEN NULLIF(LTRIM(RTRIM(Cantidad)),'') IS NULL THEN 0
              WHEN PATINDEX('%[^0-9\.,-]%', LTRIM(RTRIM(Cantidad))) > 0 THEN 0
              ELSE CAST(REPLACE(REPLACE(LTRIM(RTRIM(Cantidad)), '.', ''), ',', '.') AS DECIMAL(38,6))
            END
          ) AS DECIMAL(38,6)) AS Cantidad,
          MIN(Registro)  AS Registro,
          MAX(UsuarioID) AS UsuarioID
        FROM dbo.GPI_ConteoFisico
        WHERE ConteoID = @ConteoID
        GROUP BY
          UPPER(LTRIM(RTRIM(Item))),
          UPPER(LTRIM(RTRIM(Lote))),
          UPPER(LTRIM(RTRIM(Almacen))),
          UPPER(LTRIM(RTRIM(Localidad)));
    ";

            return await _db.QueryAsync(
                sql,
                new System.Data.SqlClient.SqlParameter("@ConteoID", conteoId)
            );
        }

        private void MergeFisicoColumnsInto(DataTable consolidado, DataTable fis)
        {
            // Asegura SOLO estas columnas (las otras ya vienen del SP y podrían ser ReadOnly)
            if (!consolidado.Columns.Contains("ConteoID"))
                consolidado.Columns.Add("ConteoID", typeof(int));
            if (!consolidado.Columns.Contains("Cantidad"))
                consolidado.Columns.Add("Cantidad", typeof(decimal));
            if (!consolidado.Columns.Contains("Registro"))
                consolidado.Columns.Add("Registro", typeof(DateTime));
            if (!consolidado.Columns.Contains("UsuarioID"))
                consolidado.Columns.Add("UsuarioID", typeof(string));

            // Índice del físico por clave (Item|Lote|Almacen|Localidad)
            string Key(string item, string lote, string alm, string loc)
                => $"{(item ?? "").Trim().ToUpperInvariant()}␟{(lote ?? "").Trim().ToUpperInvariant()}␟{(alm ?? "").Trim().ToUpperInvariant()}␟{(loc ?? "").Trim().ToUpperInvariant()}";

            var fisIndex = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow r in fis.Rows)
            {
                var k = Key(
                    r["Item"]?.ToString(),
                    r["Lote"]?.ToString(),
                    r["Almacen"]?.ToString(),
                    r["Localidad"]?.ToString()
                );
                if (!fisIndex.ContainsKey(k))
                    fisIndex[k] = r; // ya viene agrupado
            }

            // Detecta nombres de columnas del SP para clave (tolerante a acentos/mayúsculas)
            string colItem = consolidado.Columns.Contains("Item") ? "Item" :
                             (consolidado.Columns.Contains("ITEM") ? "ITEM" : "Item");
            string colLote = consolidado.Columns.Contains("Lote") ? "Lote" :
                             (consolidado.Columns.Contains("LOTE") ? "LOTE" : "Lote");
            string colAlm = consolidado.Columns.Contains("Almacen") ? "Almacen" :
                             (consolidado.Columns.Contains("ALMACEN") ? "ALMACEN" :
                             (consolidado.Columns.Contains("Almacén") ? "Almacén" : "Almacen"));
            string colLoc = consolidado.Columns.Contains("Localidad") ? "Localidad" :
                             (consolidado.Columns.Contains("LOCALIDAD") ? "LOCALIDAD" : "Localidad");

            foreach (DataRow r in consolidado.Rows)
            {
                var k = Key(
                    r[colItem]?.ToString(),
                    r[colLote]?.ToString(),
                    r[colAlm]?.ToString(),
                    r[colLoc]?.ToString()
                );

                if (fisIndex.TryGetValue(k, out var f))
                {
                    // Solo rellenamos estas columnas NUEVAS / no-readonly
                    r["ConteoID"] = f["ConteoID"];
                    r["Cantidad"] = f["Cantidad"];
                    if (!(r.Table.Columns["Registro"].ReadOnly))
                        r["Registro"] = f["Registro"] == DBNull.Value ? (object)DBNull.Value : f["Registro"];
                    if (!(r.Table.Columns["UsuarioID"].ReadOnly))
                        r["UsuarioID"] = f["UsuarioID"] ?? DBNull.Value;
                }
                else
                {
                    // Si no hubo captura física, deja valores vacíos/0 (para FALTANTES del SP)
                    if (!(r.Table.Columns["ConteoID"].ReadOnly)) r["ConteoID"] = 0;
                    if (!(r.Table.Columns["Cantidad"].ReadOnly)) r["Cantidad"] = 0m;
                    // Registro/UsuarioID los dejamos nulos si son readonly o no existen
                }
            }
        }


        private void EnsureFisicoColumnsVisibleFirst()
        {
            // Mostrar y ordenar al frente las columnas del físico (si existen)
            string[] order =
            {
        "ConteoID","Item","Lote","Cantidad","Almacen","Localidad","Registro","UsuarioID"
    };

            int displayIndex = 0;
            foreach (var name in order)
            {
                if (dgv.Columns.Contains(name))
                {
                    dgv.Columns[name].Visible = true;
                    dgv.Columns[name].DisplayIndex = displayIndex++;
                    // formatos sugeridos:
                    if (name == "Cantidad")
                        dgv.Columns[name].DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Format = "#,##0.###",
                            Alignment = DataGridViewContentAlignment.MiddleRight
                        };
                    if (name == "Registro")
                        dgv.Columns[name].DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Format = "yyyy-MM-dd HH:mm"
                        };
                }
            }
        }



        // ====================================================

        private async Task InitAsync()
        {
            _isInitializing = true;

            await LoadConteosAsync();

            cboTipo.Items.Clear();
            cboTipo.Items.Add("A) Conteo (resumen por almacén/localidad/item/lote)");
            cboTipo.Items.Add("B) Hallazgos");
            cboTipo.Items.Add("C) Consolidado (OK → HALLAZGO → FALTANTE → SOBRANTE)");
            cboTipo.SelectedIndex = -1;

            dgv.DataSource = null;
            dgv.Columns.Clear();

            _isInitializing = false;
        }

        // === Conteos en combo: [ID, Descripción] ===
        private static void AddDisplayColumnForConteos(DataTable dt)
        {
            if (dt == null) return;
            if (!dt.Columns.Contains("Descripcion")) dt.Columns.Add("Descripcion", typeof(string));
            if (!dt.Columns.Contains("Display")) dt.Columns.Add("Display", typeof(string));

            foreach (DataRow r in dt.Rows)
            {
                var id = r["ConteoID"] == DBNull.Value ? "" : r["ConteoID"].ToString();
                var desc = r["Descripcion"] == DBNull.Value ? "" : r["Descripcion"].ToString();
                r["Display"] = $"[{id}, {desc}]";
            }
        }

        private async Task LoadConteosAsync()
        {
            DataTable dt;
            try
            {
                dt = await _db.QueryProcAsync("dbo.usp_Conteos_List");
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar los conteos.\n\n" + ex.Message,
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                cboConteo.DataSource = null;
                return;
            }

            AddDisplayColumnForConteos(dt);

            cboConteo.DataSource = null;
            cboConteo.DisplayMember = null;
            cboConteo.ValueMember = null;

            cboConteo.DropDownStyle = ComboBoxStyle.DropDownList;
            cboConteo.DataSource = dt;
            cboConteo.DisplayMember = "Display";
            cboConteo.ValueMember = "ConteoID";
            cboConteo.SelectedIndex = dt.Rows.Count > 0 ? 0 : -1;
        }

        // === Generar ===
       

        private async Task GenerarAsync()
        {
            if (_isGenerating) return;
            _isGenerating = true;
            SetBusy(true);
            try
            {
                btnGenerar.Enabled = false;

                if (cboTipo.SelectedIndex < 0)
                {
                    MessageBox.Show("Selecciona un tipo de reporte.", "Aviso",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                if (cboConteo.SelectedValue == null)
                {
                    MessageBox.Show("Selecciona un ConteoID.", "Aviso",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int myReq = ++_genRequestCounter;
                int conteoId = Convert.ToInt32(cboConteo.SelectedValue);

                switch (cboTipo.SelectedIndex)
                {
                    case 0: // A) Resumen (deja como ya lo tenías)
                        {
                            var dt = await _db.QueryProcAsync("dbo.usp_Reporte_ConteoResumen",
                                new SqlParameter("@ConteoID", conteoId));
                            if (myReq != _genRequestCounter) return;
                            dgv.AutoGenerateColumns = true;
                            dgv.DataSource = dt;
                            dgv.ClearSelection();
                            ColorizeRows();
                        }
                        break;

                    case 1: // B) Hallazgos (deja como ya lo tenías)
                        {
                            var dt = await _db.QueryProcAsync("dbo.usp_Reporte_Hallazgos_Union",
                                new SqlParameter("@ConteoID", conteoId));
                            if (myReq != _genRequestCounter) return;
                            dgv.AutoGenerateColumns = true;
                            dgv.DataSource = dt;
                            dgv.ClearSelection();
                            ColorizeRows();
                        }
                        break;

                    case 2: // C) Confirmación
{
    var dt = await _db.QueryProcAsync("dbo.usp_Reporte_C_Confirmacion",
        new SqlParameter("@ConteoID", conteoId));

    dgv.AutoGenerateColumns = true;
    dgv.DataSource = dt;

    // Mostrar SOLO columnas clave, en este orden:
    string[] mostrar = {
        "ConteoID","Item","Lote","Almacen","Localidad",
        "CantidadFisica","CantidadAE","Registro","UsuarioID","Detalle","Estado"
    };
    foreach (DataGridViewColumn col in dgv.Columns)
        col.Visible = Array.IndexOf(mostrar, col.Name) >= 0;

    int idx = 0;
    foreach (var name in mostrar)
        if (dgv.Columns.Contains(name))
            dgv.Columns[name].DisplayIndex = idx++;

    // Formatos
    if (dgv.Columns.Contains("CantidadFisica"))
        dgv.Columns["CantidadFisica"].DefaultCellStyle =
            new DataGridViewCellStyle { Format = "#,##0.###", Alignment = DataGridViewContentAlignment.MiddleRight };
    if (dgv.Columns.Contains("CantidadAE"))
        dgv.Columns["CantidadAE"].DefaultCellStyle =
            new DataGridViewCellStyle { Format = "#,##0.###", Alignment = DataGridViewContentAlignment.MiddleRight };
    if (dgv.Columns.Contains("Registro"))
        dgv.Columns["Registro"].DefaultCellStyle =
            new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm" };

    dgv.ClearSelection();
    ColorizeRows(); // OK/SOBRANTE=verde, HALLAZGO=gris, FALTANTE=rojo
}
break;



                    default:
                        MessageBox.Show("Selecciona un tipo válido.", "Aviso",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al generar: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _isGenerating = false;
                btnGenerar.Enabled = true;
                SetBusy(false);
            }
        }




        private void ConfigurarGridConsolidadoDetallado()
        {
            dgv.Columns.Clear();
            dgv.AutoGenerateColumns = false;

            // ==== AE ====
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_IDItem", HeaderText = "ID Item (AE)", DataPropertyName = "AE_IDItem", Width = 120 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_NombreArticulo", HeaderText = "Nombre Artículo (AE)", DataPropertyName = "AE_NombreArticulo", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_Almacen", HeaderText = "Almacén (AE)", DataPropertyName = "AE_Almacen", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_Localidad", HeaderText = "Localidad (AE)", DataPropertyName = "AE_Localidad", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_Lote", HeaderText = "Lote (AE)", DataPropertyName = "AE_Lote", Width = 120 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_Cantidad", HeaderText = "Cantidad (AE)", DataPropertyName = "AE_Cantidad", Width = 110, DefaultCellStyle = new DataGridViewCellStyle { Format = "#,##0.###", Alignment = DataGridViewContentAlignment.MiddleRight } });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "AE_IMA_ItemStatusCode", HeaderText = "Status (AE)", DataPropertyName = "AE_IMA_ItemStatusCode", Width = 110 });

            // ==== FÍSICO ====
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_ConteoID", HeaderText = "ConteoID (Fis)", DataPropertyName = "Fis_ConteoID", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_Item", HeaderText = "Item (Fis)", DataPropertyName = "Fis_Item", Width = 120 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_Lote", HeaderText = "Lote (Fis)", DataPropertyName = "Fis_Lote", Width = 120 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_Cantidad", HeaderText = "Cantidad (Fis)", DataPropertyName = "Fis_Cantidad", Width = 110, DefaultCellStyle = new DataGridViewCellStyle { Format = "#,##0.###", Alignment = DataGridViewContentAlignment.MiddleRight } });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_Almacen", HeaderText = "Almacén (Fis)", DataPropertyName = "Fis_Almacen", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_Localidad", HeaderText = "Localidad (Fis)", DataPropertyName = "Fis_Localidad", Width = 90 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_Registro", HeaderText = "Registro (Fis)", DataPropertyName = "Fis_Registro", Width = 140, DefaultCellStyle = new DataGridViewCellStyle { Format = "yyyy-MM-dd HH:mm" } });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Fis_UsuarioID", HeaderText = "UsuarioID (Fis)", DataPropertyName = "Fis_UsuarioID", Width = 90 });

            // ==== DIF / ESTADO ====
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Diferencia", HeaderText = "Diferencia (Fis-AE)", DataPropertyName = "Diferencia", Width = 120, DefaultCellStyle = new DataGridViewCellStyle { Format = "#,##0.###", Alignment = DataGridViewContentAlignment.MiddleRight, Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold) } });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Estado", HeaderText = "Estado", DataPropertyName = "Estado", Width = 100, DefaultCellStyle = new DataGridViewCellStyle { Font = new System.Drawing.Font("Segoe UI", 9, System.Drawing.FontStyle.Bold) } });

            dgv.RowHeadersVisible = false;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.MultiSelect = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.AlternatingRowsDefaultCellStyle.BackColor = System.Drawing.Color.FromArgb(245, 248, 250);
        }

        private void ColorizeConsolidadoDetallado()
        {
            foreach (DataGridViewRow r in dgv.Rows)
            {
                var estado = (r.Cells["Estado"].Value ?? "").ToString().ToUpperInvariant();

                switch (estado)
                {
                    case "OK":
                        r.DefaultCellStyle.BackColor = System.Drawing.Color.White;
                        break;
                    case "HALLAZGO":
                        r.DefaultCellStyle.BackColor = System.Drawing.Color.LightYellow;
                        break;
                    case "FALTANTE":
                        r.DefaultCellStyle.BackColor = System.Drawing.Color.MistyRose;
                        break;
                    case "SOBRANTE":
                        r.DefaultCellStyle.BackColor = System.Drawing.Color.Honeydew;
                        break;
                    default:
                        r.DefaultCellStyle.BackColor = System.Drawing.Color.White;
                        break;
                }
            }
        }




        // === Refrescar ===
        private async Task RefrescarUIAsync()
        {
            SetBusy(true);
            try
            {
                var prevTipo = cboTipo.SelectedIndex;
                await LoadConteosAsync();
                if (prevTipo >= 0 && prevTipo < cboTipo.Items.Count)
                    cboTipo.SelectedIndex = prevTipo;

                // No generamos nada aquí
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo refrescar: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                cboConteo.DataSource = null;
                dgv.DataSource = null;
                dgv.Columns.Clear();
            }
            finally
            {
                SetBusy(false);
            }
        }

        // === Exportar ===
        private void ExportarExcel()
        {
            if (dgv.DataSource == null || dgv.Rows.Count == 0)
            {
                MessageBox.Show("No hay datos para exportar.", "Aviso",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var sfd = new SaveFileDialog
            {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"Reporte_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        SetBusy(true);
                        ExportDataGridViewToExcel(dgv, sfd.FileName);
                        MessageBox.Show("Excel generado.", "OK",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al exportar: " + ex.Message, "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    finally
                    {
                        SetBusy(false);
                    }
                }
            }
        }

        // ===== AsOf helpers (SPs existentes) =====
        private async Task<(DateTime? Ini, DateTime? Fin)> GetFechasConteoAsync(int conteoId)
        {
            var dt = await _db.QueryAsync(
                "SELECT ConteoFechaInicio, ConteoFechaFin FROM dbo.GPI_Conteos WHERE ConteoID=@Id",
                new SqlParameter("@Id", conteoId));
            if (dt.Rows.Count == 0) return (null, null);
            var row = dt.Rows[0];
            DateTime? ini = row.IsNull("ConteoFechaInicio") ? (DateTime?)null : Convert.ToDateTime(row["ConteoFechaInicio"]);
            DateTime? fin = row.IsNull("ConteoFechaFin") ? (DateTime?)null : Convert.ToDateTime(row["ConteoFechaFin"]);
            return (ini, fin);
        }





        private async Task ReporteConsolidadoAsync(int conteoId)
        {
            var (ini, fin) = await GetFechasConteoAsync(conteoId);
            string asOf = fin.HasValue ? "FIN" : (ini.HasValue ? "INICIO" : null);

            DataTable dt;
            if (asOf == null)
            {
                dt = await _db.QueryProcAsync("dbo.usp_Reporte_FisicoVsAE_ItemLote",
                    new SqlParameter("@ConteoID", conteoId));
            }
            else
            {
                dt = await _db.QueryProcAsync("dbo.usp_Reporte_Consolidado_ItemLote_AsOf",
                    new SqlParameter("@ConteoID", conteoId),
                    new SqlParameter("@AsOf", asOf));
            }

            // 💡 HAZ UNA COPIA para no heredar flags de solo lectura de origen
            dt = dt.Copy();

            // Físico (con parseo seguro)
            var fis = await GetFisicoByConteoAsync(conteoId);

            // Mezcla SOLO columnas nuevas (no escribimos en Item/Lote/Almacen/Localidad)
            MergeFisicoColumnsInto(dt, fis);

            dgv.AutoGenerateColumns = true;
            dgv.DataSource = dt;

            // Coloca adelante las columnas del físico si existen
            EnsureFisicoColumnsVisibleFirst();

            dgv.ClearSelection();
            ColorizeRows();
        }





        private async Task ReporteFisicoVsAEAsync(int conteoId)
        {
            var (ini, fin) = await GetFechasConteoAsync(conteoId);
            DataTable dt;

            if (fin.HasValue || ini.HasValue)
            {
                var asOf = fin.HasValue ? "FIN" : "INICIO";
                dt = await _db.QueryProcAsync("dbo.usp_Reporte_FisicoVsAE_ItemLote_AsOf",
                    new SqlParameter("@ConteoID", conteoId),
                    new SqlParameter("@AsOf", asOf));
            }
            else
            {
                dt = await _db.QueryProcAsync("dbo.usp_Reporte_FisicoVsAE_ItemLote",
                    new SqlParameter("@ConteoID", conteoId));
            }

            dgv.AutoGenerateColumns = true;
            dgv.DataSource = dt;
            dgv.ClearSelection();
            ColorizeRows();
        }

        // ===== Colorizado básico del grid =====
        private void ColorizeRows()
        {
            dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 248, 250);

            // Mapeo pedido:
            // OK       -> Verde
            // HALLAZGO -> Gris
            // FALTANTE -> Rojo
            // SOBRANTE -> Verde (stock de más)
            foreach (DataGridViewRow r in dgv.Rows)
            {
                string estado = "";
                if (dgv.Columns.Contains("Estado"))
                    estado = (r.Cells["Estado"].Value ?? "").ToString();
                else if (dgv.Columns.Contains("ESTADO"))
                    estado = (r.Cells["ESTADO"].Value ?? "").ToString();

                switch ((estado ?? "").Trim().ToUpperInvariant())
                {
                    case "OK":
                        r.DefaultCellStyle.BackColor = Color.Honeydew;         // verde suave
                        r.DefaultCellStyle.ForeColor = Color.DarkGreen;
                        break;
                    case "HALLAZGO":
                        r.DefaultCellStyle.BackColor = Color.Gainsboro;        // gris
                        r.DefaultCellStyle.ForeColor = Color.Black;
                        break;
                    case "FALTANTE":
                        r.DefaultCellStyle.BackColor = Color.MistyRose;        // rojo suave
                        r.DefaultCellStyle.ForeColor = Color.DarkRed;
                        break;
                    case "SOBRANTE":
                        r.DefaultCellStyle.BackColor = Color.Honeydew;         // verde
                        r.DefaultCellStyle.ForeColor = Color.DarkGreen;
                        break;
                    default:
                        // deja alternado por defecto
                        break;
                }
            }
        }


        // ===== Excel export util =====
        private void ExportDataGridViewToExcel(DataGridView grid, string path)
        {
            using (var wb = new ClosedXML.Excel.XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Reporte");

                int r = 1, c = 1;

                // Encabezados
                for (int col = 0; col < grid.Columns.Count; col++)
                {
                    var gcol = grid.Columns[col];
                    if (!gcol.Visible) continue;

                    var cell = ws.Cell(r, c);
                    cell.Value = gcol.HeaderText;
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.LightGray;
                    cell.Style.Alignment.Horizontal = ClosedXML.Excel.XLAlignmentHorizontalValues.Center;
                    c++;
                }

                // Filas
                for (int i = 0; i < grid.Rows.Count; i++)
                {
                    var grow = grid.Rows[i];
                    if (grow.IsNewRow) continue;

                    r++;
                    c = 1;

                    for (int j = 0; j < grid.Columns.Count; j++)
                    {
                        var gcol = grid.Columns[j];
                        if (!gcol.Visible) continue;

                        object val = grow.Cells[j].Value;
                        var cell = ws.Cell(r, c);

                        SetCellValueSafe(cell, val); // ← usa helper

                        // Colores de fila como en el grid
                        var back = grow.DefaultCellStyle.BackColor;
                        if (back != System.Drawing.Color.Empty && back != System.Drawing.Color.White)
                            cell.Style.Fill.BackgroundColor = ClosedXML.Excel.XLColor.FromColor(back);

                        var fore = grow.DefaultCellStyle.ForeColor;
                        if (fore != System.Drawing.Color.Empty)
                            cell.Style.Font.FontColor = ClosedXML.Excel.XLColor.FromColor(fore);

                        c++;
                    }
                }

                // Ajustes
                ws.Columns().AdjustToContents();
                if (ws.LastColumnUsed() != null)
                    ws.Range(1, 1, 1, ws.LastColumnUsed().ColumnNumber()).SetAutoFilter();
                ws.SheetView.FreezeRows(1);

                wb.SaveAs(path);
            }
        }


        // Evita "Cannot implicitly convert type 'object' to 'XLCellValue'":
        private static void SetCellValueSafe(ClosedXML.Excel.IXLCell cell, object val)
        {
            if (val == null || val == DBNull.Value)
            {
                // Para compatibilidad: limpiar contenido
                try { cell.Clear(); } catch { cell.Value = string.Empty; }
                return;
            }

            // Asigna con tipos explícitos (evita XLCellValue directo)
            switch (Type.GetTypeCode(val.GetType()))
            {
                case TypeCode.DateTime:
                    cell.Value = (DateTime)val;
                    cell.Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
                    break;

                case TypeCode.Decimal:
                    cell.Value = Convert.ToDecimal(val);
                    cell.Style.NumberFormat.Format = "#,##0.00";
                    break;

                case TypeCode.Double:
                case TypeCode.Single:
                    cell.Value = Convert.ToDouble(val);
                    cell.Style.NumberFormat.Format = "#,##0.00";
                    break;

                case TypeCode.SByte:
                case TypeCode.Byte:
                case TypeCode.Int16:
                case TypeCode.UInt16:
                case TypeCode.Int32:
                case TypeCode.UInt32:
                case TypeCode.Int64:
                case TypeCode.UInt64:
                    cell.Value = Convert.ToInt64(val);
                    cell.Style.NumberFormat.Format = "#,##0";
                    break;

                case TypeCode.Boolean:
                    cell.Value = (bool)val;
                    break;

                default:
                    cell.Value = Convert.ToString(val);
                    break;
            }
        }


    }
}
