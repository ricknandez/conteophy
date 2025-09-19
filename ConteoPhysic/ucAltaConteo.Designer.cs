using System.Drawing;
using System.Windows.Forms;

namespace ConteoPhysic
{
    partial class ucAltaConteo
    {
        private System.ComponentModel.IContainer components = null;

        // UI
        private FlowLayoutPanel topBar;
        private Label lblDescripcion;
        private TextBox txtDescripcion;
        private Button btnCrear;
        private Button btnFinalizar;
        private Button btnGuardarCambios;
        private Button btnRefrescar;
        private CheckBox chkActivoUI;
        private Label lblId;
        private Label lblInicio;
        private Label lblInicioVal;
        private Label lblFin;
        private Label lblFinVal;
        private DataGridView dgvConteos;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.topBar = new System.Windows.Forms.FlowLayoutPanel();
            this.lblDescripcion = new System.Windows.Forms.Label();
            this.txtDescripcion = new System.Windows.Forms.TextBox();
            this.chkActivoUI = new System.Windows.Forms.CheckBox();
            this.btnCrear = new System.Windows.Forms.Button();
            this.btnFinalizar = new System.Windows.Forms.Button();
            this.btnGuardarCambios = new System.Windows.Forms.Button();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.lblId = new System.Windows.Forms.Label();
            this.lblInicio = new System.Windows.Forms.Label();
            this.lblInicioVal = new System.Windows.Forms.Label();
            this.lblFin = new System.Windows.Forms.Label();
            this.lblFinVal = new System.Windows.Forms.Label();
            this.dgvConteos = new System.Windows.Forms.DataGridView();
            this.topBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConteos)).BeginInit();
            this.SuspendLayout();
            // 
            // topBar
            // 
            this.topBar.AutoScroll = true;
            this.topBar.Controls.Add(this.lblDescripcion);
            this.topBar.Controls.Add(this.txtDescripcion);
            this.topBar.Controls.Add(this.chkActivoUI);
            this.topBar.Controls.Add(this.btnCrear);
            this.topBar.Controls.Add(this.btnFinalizar);
            this.topBar.Controls.Add(this.btnGuardarCambios);
            this.topBar.Controls.Add(this.btnRefrescar);
            this.topBar.Controls.Add(this.lblId);
            this.topBar.Controls.Add(this.lblInicio);
            this.topBar.Controls.Add(this.lblInicioVal);
            this.topBar.Controls.Add(this.lblFin);
            this.topBar.Controls.Add(this.lblFinVal);
            this.topBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.topBar.Location = new System.Drawing.Point(0, 0);
            this.topBar.Name = "topBar";
            this.topBar.Padding = new System.Windows.Forms.Padding(8);
            this.topBar.Size = new System.Drawing.Size(1881, 90);
            this.topBar.TabIndex = 1;
            this.topBar.WrapContents = false;
            // 
            // lblDescripcion
            // 
            this.lblDescripcion.Location = new System.Drawing.Point(11, 8);
            this.lblDescripcion.Name = "lblDescripcion";
            this.lblDescripcion.Size = new System.Drawing.Size(100, 23);
            this.lblDescripcion.TabIndex = 0;
            // 
            // txtDescripcion
            // 
            this.txtDescripcion.Location = new System.Drawing.Point(117, 11);
            this.txtDescripcion.Name = "txtDescripcion";
            this.txtDescripcion.Size = new System.Drawing.Size(100, 22);
            this.txtDescripcion.TabIndex = 1;
            // 
            // chkActivoUI
            // 
            this.chkActivoUI.Location = new System.Drawing.Point(223, 11);
            this.chkActivoUI.Name = "chkActivoUI";
            this.chkActivoUI.Size = new System.Drawing.Size(104, 24);
            this.chkActivoUI.TabIndex = 2;
            // 
            // btnCrear
            // 
            this.btnCrear.Location = new System.Drawing.Point(333, 11);
            this.btnCrear.Name = "btnCrear";
            this.btnCrear.Size = new System.Drawing.Size(75, 23);
            this.btnCrear.TabIndex = 3;
            this.btnCrear.Text = "Crear";
            // 
            // btnFinalizar
            // 
            this.btnFinalizar.Location = new System.Drawing.Point(414, 11);
            this.btnFinalizar.Name = "btnFinalizar";
            this.btnFinalizar.Size = new System.Drawing.Size(129, 23);
            this.btnFinalizar.TabIndex = 4;
            this.btnFinalizar.Text = "Finalizar Conteo";
            // 
            // btnGuardarCambios
            // 
            this.btnGuardarCambios.Location = new System.Drawing.Point(549, 11);
            this.btnGuardarCambios.Name = "btnGuardarCambios";
            this.btnGuardarCambios.Size = new System.Drawing.Size(81, 23);
            this.btnGuardarCambios.TabIndex = 5;
            this.btnGuardarCambios.Text = "Guardar ";
            // 
            // btnRefrescar
            // 
            this.btnRefrescar.Location = new System.Drawing.Point(636, 11);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.Size = new System.Drawing.Size(75, 23);
            this.btnRefrescar.TabIndex = 6;
            this.btnRefrescar.Text = "Refrescar";
            // 
            // lblId
            // 
            this.lblId.Location = new System.Drawing.Point(717, 8);
            this.lblId.Name = "lblId";
            this.lblId.Size = new System.Drawing.Size(100, 23);
            this.lblId.TabIndex = 7;
            // 
            // lblInicio
            // 
            this.lblInicio.Location = new System.Drawing.Point(823, 8);
            this.lblInicio.Name = "lblInicio";
            this.lblInicio.Size = new System.Drawing.Size(100, 23);
            this.lblInicio.TabIndex = 8;
            // 
            // lblInicioVal
            // 
            this.lblInicioVal.Location = new System.Drawing.Point(929, 8);
            this.lblInicioVal.Name = "lblInicioVal";
            this.lblInicioVal.Size = new System.Drawing.Size(100, 23);
            this.lblInicioVal.TabIndex = 9;
            // 
            // lblFin
            // 
            this.lblFin.Location = new System.Drawing.Point(1035, 8);
            this.lblFin.Name = "lblFin";
            this.lblFin.Size = new System.Drawing.Size(100, 23);
            this.lblFin.TabIndex = 10;
            // 
            // lblFinVal
            // 
            this.lblFinVal.Location = new System.Drawing.Point(1141, 8);
            this.lblFinVal.Name = "lblFinVal";
            this.lblFinVal.Size = new System.Drawing.Size(100, 23);
            this.lblFinVal.TabIndex = 11;
            // 
            // dgvConteos
            // 
            this.dgvConteos.ColumnHeadersHeight = 29;
            this.dgvConteos.Location = new System.Drawing.Point(14, 96);
            this.dgvConteos.Name = "dgvConteos";
            this.dgvConteos.RowHeadersWidth = 51;
            this.dgvConteos.Size = new System.Drawing.Size(1792, 798);
            this.dgvConteos.TabIndex = 0;
            // 
            // ucAltaConteo
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.dgvConteos);
            this.Controls.Add(this.topBar);
            this.Name = "ucAltaConteo";
            this.Size = new System.Drawing.Size(1881, 957);
            this.topBar.ResumeLayout(false);
            this.topBar.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvConteos)).EndInit();
            this.ResumeLayout(false);

        }
    }
}
