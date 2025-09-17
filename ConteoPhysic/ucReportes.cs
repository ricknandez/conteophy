using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic // <-- ajusta si tu namespace es otro
{
    public partial class ucReportes : UserControl
    {
        private readonly DataAccess _db;
        private bool _isInitializing = false;


        private readonly ComboBox cboConteo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox cboTipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 380 };
        private readonly Button btnGenerar = new Button { Text = "Generar" };
        private readonly DataGridView dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        };

        // --- Vista lógica principal ---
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
            var cs = ConfigurationManager.ConnectionStrings["DBConnectionString"].ConnectionString;
            _db = new DataAccess(cs);

            var top = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8)
            };

            top.Controls.Add(new Label { Text = "Master Conteo:", AutoSize = true, Padding = new Padding(0, 10, 8, 0) });
            top.Controls.Add(cboConteo);
            top.Controls.Add(new Label { Text = "Tipo de Reporte:", AutoSize = true, Padding = new Padding(16, 10, 8, 0) });
            top.Controls.Add(cboTipo);
            top.Controls.Add(btnGenerar);

            Controls.Add(dgv);
            Controls.Add(top);

            Load += async (s, e) => await InitAsync();
            btnGenerar.Click += async (s, e) => await GenerarAsync();
            dgv.DataBindingComplete += (s, e) => ColorizeRows();

        }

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


            cboTipo.Items.Clear();
            cboTipo.Items.Add("A) Conteo (resumen por almacén/localidad/item/lote)");
            cboTipo.Items.Add("B) Hallazgos");
            cboTipo.Items.Add("C) Consolidado (OK → HALLAZGO → FALTANTE → SOBRANTE)"); // << cambio: usar consolidado
            cboTipo.SelectedIndex = 2;


            _isInitializing = false;

            // 4) Generar automáticamente ya con todo listo
            await GenerarAsync();
        }

        private async Task GenerarAsync()
        {
            if (cboConteo.SelectedValue == null)
            {
                MessageBox.Show("Selecciona un ConteoID.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int conteoId = Convert.ToInt32(cboConteo.SelectedValue);

            switch (cboTipo.SelectedIndex)
            {
                case 0: await ReporteConteoAsync(conteoId); break;
                case 1: await ReporteHallazgosAsync(conteoId); break;
                case 2: await ReporteFisicoVsAEAsync(conteoId); break;
                default: MessageBox.Show("Selecciona un tipo de reporte.", "Aviso"); break;
            }
            // Consolidado: OK -> HALLAZGO -> FALTANTE -> SOBRANTE
            dgv.DataSource = await _db.QueryProcAsync(
            "dbo.usp_Reporte_Consolidado_ItemLote_AsOf",
                new SqlParameter("@ConteoID", conteoId),
                new SqlParameter("@AsOf", "FIN") // o "INICIO"
            );
            dgv.AutoGenerateColumns = true;
           // dgv.DataSource = dt;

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
            dgv.AutoGenerateColumns = true;   // por si tenías columnas fijas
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


    }
}
