using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic 
{
    public partial class ucReportes : UserControl
    {
        private readonly DataAccess _db;

        private readonly ComboBox cboConteo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        private readonly ComboBox cboTipo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
        private readonly Button btnGenerar = new Button { Text = "Generar" };
        private readonly DataGridView dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        // Si tus columnas LÓGICAS tienen otros nombres, cámbialas aquí:
        private const string LOG_Item = "Item";
        private const string LOG_Almacen = "Almacen";
        private const string LOG_Localidad = "Localidad";
        private const string LOG_Cantidad = "Cantidad";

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
        }

        private async Task InitAsync()
        {
            // Llenar el combo de Conteos
            string sql = @"
SELECT ConteoID,
       Descripcion + ' [' + CONVERT(varchar(10), ConteoFechaInicio, 120) + ']' AS T
FROM GPI_Conteos
ORDER BY ConteoID DESC;";
            var dt = await _db.QueryAsync(sql);
            cboConteo.DataSource = dt;
            cboConteo.DisplayMember = "T";
            cboConteo.ValueMember = "ConteoID";

            // Tipos de reporte
            cboTipo.Items.Clear();
            cboTipo.Items.Add("A) Conteo (resumen por almacén/localidad/item)");
            cboTipo.Items.Add("B) Hallazgos");
            cboTipo.Items.Add("C) Físico vs Lógico (diferencias)");
            cboTipo.SelectedIndex = 0;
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
                case 2: await ReporteFisicoVsLogicoAsync(conteoId); break;
                default: MessageBox.Show("Selecciona un tipo de reporte.", "Aviso"); break;
            }
        }

        private async Task ReporteConteoAsync(int conteoId)
        {
            string sql = @"
SELECT
    f.Almacen,
    f.Localidad,
    f.Item,
    SUM(f.Cantidad) AS CantidadFisica,
    COUNT(*)       AS Registros
FROM GPI_ConteoFisico f
WHERE f.ConteoID = @ConteoID
GROUP BY f.Almacen, f.Localidad, f.Item
ORDER BY f.Almacen, f.Localidad, f.Item;";
            dgv.DataSource = await _db.QueryAsync(sql, new SqlParameter("@ConteoID", conteoId));
        }

        private async Task ReporteHallazgosAsync(int conteoId)
        {
            string sql = @"
SELECT
    h.Almacen,
    h.Localidad,
    h.Item,
    h.Cantidad,
    h.Registro,
    h.UsuarioID,
    h.Detalle
FROM GPI_ConteoFisHallazgo h
WHERE h.ConteoID = @ConteoID
ORDER BY h.Almacen, h.Localidad, h.Item;";
            dgv.DataSource = await _db.QueryAsync(sql, new SqlParameter("@ConteoID", conteoId));
        }

        private async Task ReporteFisicoVsLogicoAsync(int conteoId)
        {
            // Usa los alias constantes por si tus nombres cambian
            string sql = $@"
WITH Fisico AS (
    SELECT Item, Almacen, Localidad, SUM(Cantidad) AS CantidadFisica
    FROM GPI_ConteoFisico
    WHERE ConteoID = @ConteoID
    GROUP BY Item, Almacen, Localidad
),
Logico AS (
    SELECT [{LOG_Item}] AS Item,
           [{LOG_Almacen}] AS Almacen,
           [{LOG_Localidad}] AS Localidad,
           SUM([{LOG_Cantidad}]) AS CantidadLogica
    FROM GPI_Conteologico
    GROUP BY [{LOG_Item}], [{LOG_Almacen}], [{LOG_Localidad}]
)
SELECT 
    COALESCE(F.Item, L.Item) AS Item,
    COALESCE(F.Almacen, L.Almacen) AS Almacen,
    COALESCE(F.Localidad, L.Localidad) AS Localidad,
    ISNULL(F.CantidadFisica, 0) AS CantidadFisica,
    ISNULL(L.CantidadLogica, 0) AS CantidadLogica,
    ISNULL(F.CantidadFisica, 0) - ISNULL(L.CantidadLogica, 0) AS Diferencia
FROM Fisico F
FULL OUTER JOIN Logico L
    ON F.Item = L.Item AND F.Almacen = L.Almacen AND F.Localidad = L.Localidad
ORDER BY Item, Almacen, Localidad;";
            dgv.DataSource = await _db.QueryAsync(sql, new SqlParameter("@ConteoID", conteoId));
        }
    }
}
