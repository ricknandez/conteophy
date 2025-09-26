using System.Windows.Forms;
using System.Drawing;

namespace ConteoPhysic
{
    partial class ucReportes
    {
        private System.ComponentModel.IContainer components = null;

        // Controles de UI (creados por el diseñador)
        private FlowLayoutPanel topPanel;
        private Label lblMaster;
        private ComboBox cboConteo;         
        private Label lblTipo;
        private ComboBox cboTipo;
        private Button btnGenerar;
        private DataGridView dgv;
        //private Button btnRefrescar;

        private Label lblVistaActual;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.topPanel = new System.Windows.Forms.FlowLayoutPanel();
            this.lblMaster = new System.Windows.Forms.Label();
            this.cboConteo = new System.Windows.Forms.ComboBox();
            this.lblTipo = new System.Windows.Forms.Label();
            this.cboTipo = new System.Windows.Forms.ComboBox();
            this.btnGenerar = new System.Windows.Forms.Button();
            this.btnExportar = new System.Windows.Forms.Button();
            this.dgv = new System.Windows.Forms.DataGridView();
            this.btnRefrescar = new System.Windows.Forms.Button();
            this.topPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).BeginInit();
            this.SuspendLayout();
            // 
            // lblVistaActual
            // lblVistaActual
            this.lblVistaActual = new System.Windows.Forms.Label();
            this.lblVistaActual.AutoSize = true;
            this.lblVistaActual.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
            this.lblVistaActual.ForeColor = System.Drawing.Color.DimGray;
            this.lblVistaActual.Margin = new System.Windows.Forms.Padding(12, 8, 0, 0);
            this.lblVistaActual.Name = "lblVistaActual";
            this.lblVistaActual.Size = new System.Drawing.Size(160, 15);
            this.lblVistaActual.TabIndex = 1000;
            this.lblVistaActual.Text = "Vista: (sin generar todavía)";
            this.topPanel.Controls.Add(this.lblVistaActual);

            // topPanel
            // 
            this.topPanel.AutoScroll = true;
            this.topPanel.Controls.Add(this.lblMaster);
            this.topPanel.Controls.Add(this.cboConteo);
            this.topPanel.Controls.Add(this.lblTipo);
            this.topPanel.Controls.Add(this.cboTipo);
            this.topPanel.Controls.Add(this.btnGenerar);
            this.topPanel.Controls.Add(this.btnExportar);
            this.topPanel.Controls.Add(this.btnRefrescar);
            this.topPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this.topPanel.Location = new System.Drawing.Point(0, 0);
            this.topPanel.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.topPanel.Name = "topPanel";
            this.topPanel.Padding = new System.Windows.Forms.Padding(6, 6, 6, 6);
            this.topPanel.Size = new System.Drawing.Size(1391, 36);
            this.topPanel.TabIndex = 1;
            this.topPanel.WrapContents = false;
            // 
            // lblMaster
            // 
            this.lblMaster.AutoSize = true;
            this.lblMaster.Location = new System.Drawing.Point(8, 6);
            this.lblMaster.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblMaster.Name = "lblMaster";
            this.lblMaster.Padding = new System.Windows.Forms.Padding(0, 8, 6, 0);
            this.lblMaster.Size = new System.Drawing.Size(85, 21);
            this.lblMaster.TabIndex = 0;
            this.lblMaster.Text = "Master Conteo:";
            // 
            // cboConteo
            // 
            this.cboConteo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboConteo.Location = new System.Drawing.Point(97, 8);
            this.cboConteo.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.cboConteo.Name = "cboConteo";
            this.cboConteo.Size = new System.Drawing.Size(166, 21);
            this.cboConteo.TabIndex = 1;
            // 
            // lblTipo
            // 
            this.lblTipo.AutoSize = true;
            this.lblTipo.Location = new System.Drawing.Point(267, 6);
            this.lblTipo.Margin = new System.Windows.Forms.Padding(2, 0, 2, 0);
            this.lblTipo.Name = "lblTipo";
            this.lblTipo.Padding = new System.Windows.Forms.Padding(12, 8, 6, 0);
            this.lblTipo.Size = new System.Drawing.Size(105, 21);
            this.lblTipo.TabIndex = 2;
            this.lblTipo.Text = "Tipo de Reporte:";
            // 
            // cboTipo
            // 
            this.cboTipo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboTipo.Location = new System.Drawing.Point(376, 8);
            this.cboTipo.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.cboTipo.Name = "cboTipo";
            this.cboTipo.Size = new System.Drawing.Size(286, 21);
            this.cboTipo.TabIndex = 3;
            // 
            // btnGenerar
            // 
            this.btnGenerar.Location = new System.Drawing.Point(666, 8);
            this.btnGenerar.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.btnGenerar.Name = "btnGenerar";
            this.btnGenerar.Size = new System.Drawing.Size(56, 19);
            this.btnGenerar.TabIndex = 4;
            this.btnGenerar.Text = "Generar";
            // 
            // btnExportar
            // 
            this.btnExportar.Location = new System.Drawing.Point(726, 8);
            this.btnExportar.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.btnExportar.Name = "btnExportar";
            this.btnExportar.Size = new System.Drawing.Size(56, 19);
            this.btnExportar.TabIndex = 5;
            this.btnExportar.Text = "export";
            this.btnExportar.Click += new System.EventHandler(this.btnExportar_Click);
            // 
            // dgv
            // 
            this.dgv.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.Fill;
            this.dgv.ColumnHeadersHeight = 29;
            this.dgv.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dgv.Location = new System.Drawing.Point(0, 36);
            this.dgv.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.dgv.Name = "dgv";
            this.dgv.ReadOnly = true;
            this.dgv.RowHeadersWidth = 51;
            this.dgv.Size = new System.Drawing.Size(1391, 716);
            this.dgv.TabIndex = 0;
            // 
            // btnRefrescar
            // 
            this.btnRefrescar.Location = new System.Drawing.Point(787, 9);
            this.btnRefrescar.Name = "btnRefrescar";
            this.btnRefrescar.Size = new System.Drawing.Size(75, 23);
            this.btnRefrescar.TabIndex = 6;
            this.btnRefrescar.Text = "Refrescar";
            this.btnRefrescar.UseVisualStyleBackColor = true;
          //  this.btnRefrescar.Click += new System.EventHandler(this.btnRefrescar_Click);
            // 
            // ucReportes
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.dgv);
            this.Controls.Add(this.topPanel);
            this.Margin = new System.Windows.Forms.Padding(2, 2, 2, 2);
            this.Name = "ucReportes";
            this.Size = new System.Drawing.Size(1391, 752);
            this.topPanel.ResumeLayout(false);
            this.topPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgv)).EndInit();
            this.ResumeLayout(false);

        }

        private Button btnExportar;
        private Button btnRefrescar;
    }
}
