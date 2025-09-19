using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;
using System.Drawing;
using System.Globalization;



namespace ConteoPhysic
{
    public partial class ucReportes : UserControl
    {
        private readonly DataAccess _db;
        private bool _isInitializing = false;

        // --- Constantes de tu vista lógica principal (las dejé por si las usas más adelante) ---
        private const string AE_TABLA = "dbo.AE_ListarLotes";
        private const string AE_ID_ITEM = "ID Item";
        private const string AE_NOMBRE = "Nombre Artículo";
        private const string AE_UM = "U.M.";
        private const string AE_ALMACEN = "Almacén";
        private const string AE_LOCALIDAD = "Localidad";
        private const string AE_LOTE = "Lote";
        private const string AE_CANTIDAD = "Cantidad";

        public ucReportes()
        {
            InitializeComponent(); // crea los controles del Designer

            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs);

            // Wirear eventos aquí (más limpio para mantenimiento)
            this.Load += async (s, e) => await InitAsync();
            this.btnGenerar.Click += async (s, e) => await GenerarAsync();
            this.dgv.DataBindingComplete += (s, e) => ColorizeRows();
        }

        // Si prefieres handlers “nombrados”, descomenta el wiring en el .Designer
        // y usa estas firmes:
        // private async void ucReportes_Load(object sender, EventArgs e) => await InitAsync();
        // private async void btnGenerar_Click(object sender, EventArgs e) => await GenerarAsync();
        // private void dgv_DataBindingComplete(object sender, DataGridViewBindingCompleteEventArgs e) => ColorizeRows();

        private async Task InitAsync()
        {
            _isInitializing = true;

            // 1) Cargar Conteos
            var dt = await _db.QueryAsync(@"
                SELECT ConteoID,
                       Descripcion + ' [' + CONVERT(varchar(10), ConteoFechaInicio, 120) + ']' AS T
                FROM GPI_Conteos
                ORDER BY ConteoID DESC;");
            cboConteo.DataSource = dt;
            cboConteo.DisplayMember = "T";
            cboConteo.ValueMember = "ConteoID";

            // 2) Seleccionar activo si lo hay
            var dtActivo = await _db.QueryAsync("SELECT TOP 1 ConteoID FROM GPI_Conteos WHERE Activo=1 ORDER BY ConteoID DESC");
            if (dtActivo.Rows.Count > 0)
                cboConteo.SelectedValue = Convert.ToInt32(dtActivo.Rows[0]["ConteoID"]);

            // 3) Cargar tipos de reporte
            cboTipo.Items.Clear();
            cboTipo.Items.Add("A) Conteo (resumen por almacén/localidad/item/lote)");
            cboTipo.Items.Add("B) Hallazgos");
            cboTipo.Items.Add("C) Consolidado (OK → HALLAZGO → FALTANTE → SOBRANTE)");
            cboTipo.SelectedIndex = 2;

            _isInitializing = false;

            // 4) Generar automáticamente ya con todo listo
            await GenerarAsync();
        }
        private int _genRequestCounter = 0;
        private bool _isGenerating = false;

        private async Task GenerarAsync()
        {
            if (_isGenerating) return; // evita reentradas
            _isGenerating = true;

            try
            {
                btnGenerar.Enabled = false;
                Cursor = Cursors.WaitCursor;

                int myReq = ++_genRequestCounter; // snapshot

                if (cboConteo.SelectedValue == null)
                {
                    MessageBox.Show("Selecciona un ConteoID.", "Aviso",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                int conteoId = Convert.ToInt32(cboConteo.SelectedValue);

                DataTable dt = null;

                switch (cboTipo.SelectedIndex)
                {
                    case 0:
                        // A) Resumen
                        dt = await _db.QueryProcAsync("dbo.usp_Reporte_ConteoResumen",
                                new SqlParameter("@ConteoID", conteoId));
                        break;

                    case 1:
                        // B) Hallazgos
                        dt = await _db.QueryProcAsync("dbo.usp_Reporte_Hallazgos_Union",
                                new SqlParameter("@ConteoID", conteoId));
                        break;

                    case 2:
                        // C) Físico vs AE (y, si así lo quieres, luego Consolidado)
                        dt = await _db.QueryProcAsync("dbo.usp_Reporte_FisicoVsAE_ItemLote_AsOf",
                                new SqlParameter("@ConteoID", conteoId),
                                new SqlParameter("@AsOf", "FIN"));

                        // Si quieres que C muestre además el consolidado, puedes
                        // unirlo o mostrarlo en otra pestaña. Si decides
                        // pisar el dt con Consolidado, hazlo conscientemente:
                        // dt = await _db.QueryProcAsync("dbo.usp_Reporte_Consolidado_ItemLote_AsOf",
                        //         new SqlParameter("@ConteoID", conteoId),
                        //         new SqlParameter("@AsOf", "FIN"));
                        break;

                    default:
                        MessageBox.Show("Selecciona un tipo de reporte.", "Aviso");
                        return;
                }

                // Ignora si ya hubo otra petición más reciente
                if (myReq != _genRequestCounter) return;

                dgv.AutoGenerateColumns = true;
                dgv.DataSource = dt;                // ← ya no se pisa con Consolidado
                dgv.ClearSelection();
                ColorizeRows();                     // si aplica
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
                Cursor = Cursors.Default;
            }
        }

        // A) Resumen físico
        private async Task ReporteConteoAsync(int conteoId)
        {
            dgv.DataSource = await _db.QueryAsync(
                "EXEC dbo.usp_Reporte_ConteoResumen @ConteoID",
                new SqlParameter("@ConteoID", conteoId));
        }

        // B) Hallazgos
        private async Task ReporteHallazgosAsync(int conteoId)
        {
            dgv.DataSource = await _db.QueryAsync(
                "EXEC dbo.usp_Reporte_Hallazgos_Union @ConteoID",
                new SqlParameter("@ConteoID", conteoId));
        }

        // C) Físico vs AE_ListarLotes
        private async Task ReporteFisicoVsAEAsync(int conteoId)
        {
            var dt = await _db.QueryAsync(
                "EXEC dbo.usp_Reporte_FisicoVsAE_ItemLote_AsOf @ConteoID = @ConteoID, @AsOf = @AsOf",
                new SqlParameter("@ConteoID", conteoId),
                new SqlParameter("@AsOf", "FIN") // o "INICIO"
            );

            dgv.AutoGenerateColumns = true;
            dgv.DataSource = dt;
        }

        private void ColorizeRows()
        {
            if (!dgv.Columns.Contains("Estado")) return;

            foreach (DataGridViewRow r in dgv.Rows)
            {
                var estado = (r.Cells["Estado"].Value ?? "").ToString().ToUpperInvariant();

                if (estado == "OK")
                {
                    r.DefaultCellStyle.BackColor = System.Drawing.Color.Honeydew;    // VERDE
                    r.DefaultCellStyle.ForeColor = System.Drawing.Color.DarkGreen;
                }
                else if (estado == "FALTANTE")
                {
                    r.DefaultCellStyle.BackColor = System.Drawing.Color.MistyRose;   // ROJO
                    r.DefaultCellStyle.ForeColor = System.Drawing.Color.Maroon;
                }
                else if (estado == "HALLAZGO")
                {
                    r.DefaultCellStyle.BackColor = System.Drawing.Color.Gainsboro;   // GRIS
                    r.DefaultCellStyle.ForeColor = System.Drawing.Color.DimGray;
                }
            }
        }

        private void btnExportar_Click(object sender, EventArgs e)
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
                        ExportDataGridViewToExcel(dgv, sfd.FileName);
                        MessageBox.Show("Excel generado.", "OK",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error al exportar: " + ex.Message, "Error",
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ExportDataGridViewToExcel(DataGridView grid, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Reporte");

                int r = 1, c = 1;

                // Encabezados
                for (int col = 0; col < grid.Columns.Count; col++)
                {
                    var gcol = grid.Columns[col];
                    if (!gcol.Visible) continue;

                    ws.Cell(r, c).Value = gcol.HeaderText ?? string.Empty;
                    ws.Cell(r, c).Style.Font.Bold = true;
                    ws.Cell(r, c).Style.Fill.BackgroundColor = XLColor.LightGray;
                    ws.Cell(r, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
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

                        var cell = ws.Cell(r, c);
                        var val = grow.Cells[j].Value;

                        // --- Asignación de valor compatible con ClosedXML 0.105+ ---
                        if (val == null || val == DBNull.Value)
                        {
                            cell.Value = string.Empty;
                        }
                        else if (val is DateTime dt)
                        {
                            cell.Value = dt;
                            // Usa el formato del grid si viene definido, si no uno por defecto
                            var fmt = grow.Cells[j].InheritedStyle?.Format;
                            cell.Style.DateFormat.Format = string.IsNullOrWhiteSpace(fmt) ? "yyyy-MM-dd HH:mm" : fmt;
                        }
                        else if (val is DateTimeOffset dto)
                        {
                            cell.Value = dto.LocalDateTime;
                            cell.Style.DateFormat.Format = "yyyy-MM-dd HH:mm";
                        }
                        else if (val is bool b)
                        {
                            cell.Value = b;
                        }
                        else if (val is byte || val is sbyte ||
                                 val is short || val is ushort ||
                                 val is int || val is uint ||
                                 val is long || val is ulong)
                        {
                            cell.Value = Convert.ToDouble(val, CultureInfo.InvariantCulture);
                            // Formato numérico si el grid tiene uno
                            var fmt = grow.Cells[j].InheritedStyle?.Format;
                            if (!string.IsNullOrWhiteSpace(fmt)) cell.Style.NumberFormat.Format = fmt;
                        }
                        else if (val is float || val is double || val is decimal)
                        {
                            cell.Value = Convert.ToDouble(val, CultureInfo.InvariantCulture);
                            var fmt = grow.Cells[j].InheritedStyle?.Format;
                            cell.Style.NumberFormat.Format = string.IsNullOrWhiteSpace(fmt) ? "#,##0.00" : fmt;
                        }
                        else
                        {
                            // Último recurso: texto
                            cell.Value = Convert.ToString(val, CultureInfo.CurrentCulture) ?? string.Empty;
                        }

                        // --- Estilos opcionales según tu DataGridView ---
                        // Color de fondo de la fila (si usas ColorizeRows)
                        var back = grow.DefaultCellStyle?.BackColor ?? Color.Empty;
                        if (back != Color.Empty && back != Color.White)
                            cell.Style.Fill.BackgroundColor = XLColor.FromColor(back);

                        // Color de fuente
                        var fore = grow.DefaultCellStyle?.ForeColor ?? Color.Empty;
                        if (fore != Color.Empty)
                            cell.Style.Font.FontColor = XLColor.FromColor(fore);

                        // Alineación opcional basada en tipo
                        if (cell.DataType == XLDataType.Number || cell.DataType == XLDataType.DateTime)
                            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                        c++;
                    }
                }

                // Auto-anchos
                ws.Columns().AdjustToContents();

                // Filtro y congelar encabezados
                if (ws.LastColumnUsed() != null)
                {
                    ws.Range(1, 1, 1, ws.LastColumnUsed().ColumnNumber()).SetAutoFilter();
                }
                ws.SheetView.FreezeRows(1);

                wb.SaveAs(path);
            }
        }

    }
}
