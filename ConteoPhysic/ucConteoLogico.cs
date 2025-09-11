using System;
using System.Configuration;
using System.Data;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ConteoPhysic 
{
    public partial class ucConteoLogico : UserControl
    {
        private readonly DataAccess _db;

        private readonly DataGridView dgv = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        private readonly Button btnCargarLogico = new Button { Text = "Cargar Lógico" };
        private readonly Button btnCopiarAViewer = new Button { Text = "Copiar a VIEWER" };
        private readonly Button btnLimpiarViewer = new Button { Text = "Limpiar VIEWER" };
        private readonly Button btnVerViewer = new Button { Text = "Ver VIEWER" };

        public ucConteoLogico()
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

            top.Controls.AddRange(new Control[]
            {
                btnCargarLogico, btnCopiarAViewer, btnLimpiarViewer, btnVerViewer
            });

            Controls.Add(dgv);
            Controls.Add(top);

            btnCargarLogico.Click += async (s, e) => await CargarLogicoAsync();
            btnCopiarAViewer.Click += async (s, e) => await CopiarAViewerAsync();
            btnLimpiarViewer.Click += async (s, e) => await LimpiarViewerAsync();
            btnVerViewer.Click += async (s, e) => await VerViewerAsync();
        }

        private async Task CargarLogicoAsync()
        {
            string sql = @"SELECT * FROM GPI_Conteologico";
            dgv.DataSource = await _db.QueryAsync(sql);
        }

        private async Task VerViewerAsync()
        {
            string sql = @"
IF OBJECT_ID('dbo.GPI_ConteoLogicoVIEWER','U') IS NULL
BEGIN
    SELECT TOP 0 * FROM GPI_Conteologico; -- solo para devolver esquema vacío
END
ELSE
BEGIN
    SELECT * FROM GPI_ConteoLogicoVIEWER;
END";
            dgv.DataSource = await _db.QueryAsync(sql);
        }

        private async Task CopiarAViewerAsync()
        {
            string sql = @"
IF OBJECT_ID('dbo.GPI_ConteoLogicoVIEWER','U') IS NULL
BEGIN
    SELECT TOP 0 * INTO GPI_ConteoLogicoVIEWER FROM GPI_Conteologico;
END;

TRUNCATE TABLE GPI_ConteoLogicoVIEWER;
INSERT INTO GPI_ConteoLogicoVIEWER SELECT * FROM GPI_Conteologico;";
            await _db.ExecAsync(sql);
            MessageBox.Show("Copia realizada a GPI_ConteoLogicoVIEWER.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task LimpiarViewerAsync()
        {
            string sql = @"
IF OBJECT_ID('dbo.GPI_ConteoLogicoVIEWER','U') IS NOT NULL
    TRUNCATE TABLE GPI_ConteoLogicoVIEWER;";
            await _db.ExecAsync(sql);
            MessageBox.Show("VIEWER limpiado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
