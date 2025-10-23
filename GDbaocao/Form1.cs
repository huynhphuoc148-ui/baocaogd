using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace GDbaocao
{
    public partial class Form1 : Form
    {
        string connectionString = @"Data Source=LAPTOP-ECRHATES\MSSQLSERVER02;Initial Catalog=QuanLyChiTieu;Integrated Security=True";

        public Form1()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            DataTable dt = GetData();
            if (dt == null || dt.Rows.Count == 0)
            {
                MessageBox.Show("Không có dữ liệu trong bảng ChiTieu!");
                return;
            }

            LoadSummary(dt);
            LoadPieChart(dt);
            LoadWeeklyChart(dt);
            LoadQuarterChart(dt);
            LoadMonthlyTrendChart(dt); // <-- thêm Chart4
            LoadDetailTable(dt);
        }

        private DataTable GetData()
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                string query = "SELECT MaLoai, SoTien, NgayChi FROM ChiTieu";
                SqlDataAdapter da = new SqlDataAdapter(query, conn);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        private string FormatMoney(decimal money)
        {
            return string.Format("{0:N0} đ", money);
        }

        // ===== SUMMARY =====
        private void LoadSummary(DataTable dt)
        {
            LoadCategorySummary(dt, 1, label4, label5, label3);
            LoadCategorySummary(dt, 2, label7, label9, label6);
            LoadCategorySummary(dt, 3, label11, label13, label10);
            LoadCategorySummary(dt, 4, label15, label17, label14);
        }

        private void LoadCategorySummary(DataTable dt, int maLoai, Label labelKhoan, Label labelPhanTram, Label labelTien)
        {
            int soKhoan = dt.AsEnumerable().Count(row => Convert.ToInt32(row["MaLoai"]) == maLoai);
            decimal tongLoai = dt.AsEnumerable()
                .Where(row => Convert.ToInt32(row["MaLoai"]) == maLoai)
                .Sum(row => row.Field<decimal>("SoTien"));
            decimal tongTatCa = dt.AsEnumerable().Sum(row => row.Field<decimal>("SoTien"));
            decimal phanTram = tongTatCa > 0 ? (tongLoai / tongTatCa) * 100 : 0;

            labelKhoan.Text = soKhoan + " khoản chi";
            labelPhanTram.Text = phanTram.ToString("0.##") + "%";
            labelTien.Text = FormatMoney(tongLoai);
        }

        // ===== PIE CHART THEO LOẠI =====
        private void LoadPieChart(DataTable dt)
        {
            chart1.Series.Clear();

            Series series = new Series("Tổng chi theo loại");
            series.ChartType = SeriesChartType.Pie;
            series.IsValueShownAsLabel = true;
            series.Label = "#PERCENT{P1}";
            series.LegendText = "#VALX";

            AddPiePoint(series, dt, 1, "Sinh hoạt cá nhân");
            AddPiePoint(series, dt, 2, "Tiện ích");
            AddPiePoint(series, dt, 3, "Giải trí - du lịch");
            AddPiePoint(series, dt, 4, "Tiết kiệm / khác");

            chart1.Series.Add(series);
            if (chart1.Legends.Count > 0) chart1.Legends[0].Enabled = true;
        }

        private void AddPiePoint(Series series, DataTable dt, int maLoai, string tenLoai)
        {
            decimal tongLoai = dt.AsEnumerable()
                .Where(row => Convert.ToInt32(row["MaLoai"]) == maLoai)
                .Sum(row => row.Field<decimal>("SoTien"));
            series.Points.AddXY(tenLoai, (double)tongLoai);
        }

        // ===== PIE CHART THEO TUẦN =====
        private void LoadWeeklyChart(DataTable dt)
        {
            chart2.Series.Clear();

            Series series = new Series("Chi tiêu theo tuần");
            series.ChartType = SeriesChartType.Pie;
            series.IsValueShownAsLabel = true;
            series.Label = "#PERCENT{P1}";
            series.LegendText = "#VALX";

            var dtThisMonth = dt.AsEnumerable()
                .Where(r => Convert.ToDateTime(r["NgayChi"]).Month == DateTime.Now.Month &&
                            Convert.ToDateTime(r["NgayChi"]).Year == DateTime.Now.Year)
                .CopyToDataTableOrEmpty();

            var query = dtThisMonth.AsEnumerable()
                .GroupBy(row => ((Convert.ToDateTime(row["NgayChi"]).Day - 1) / 7) + 1)
                .Select(g => new
                {
                    TuanKey = g.Key,
                    TuanLabel = "Tuần " + g.Key,
                    TongTien = g.Sum(r => r.Field<decimal>("SoTien"))
                })
                .OrderBy(x => x.TuanKey)
                .ToList();

            for (int week = 1; week <= 4; week++)
            {
                var w = query.FirstOrDefault(q => q.TuanKey == week);
                if (w != null)
                    series.Points.AddXY(w.TuanLabel, (double)w.TongTien);
                else
                    series.Points.AddXY("Tuần " + week, 0.0);
            }

            chart2.Series.Add(series);
            if (chart2.Legends.Count > 0) chart2.Legends[0].Enabled = true;
        }

        // ===== QUARTER CHART =====
        private void LoadQuarterChart(DataTable dt)
        {
            chart3.Series.Clear();

            if (chart3.ChartAreas.Count == 0) chart3.ChartAreas.Add(new ChartArea("Default"));
            chart3.ChartAreas[0].AxisX.Title = "Quý";
            chart3.ChartAreas[0].AxisY.Title = "Tổng chi (triệu VND)";
            chart3.Titles.Clear();
            chart3.Titles.Add("Chi tiêu theo quý");

            Series series = new Series("Chi tiêu theo quý");
            series.ChartType = SeriesChartType.Column;
            series.IsValueShownAsLabel = true;

            var quarters = new Dictionary<string, decimal>()
            {
                { "Quý 1", 0M }, { "Quý 2", 0M }, { "Quý 3", 0M }, { "Quý 4", 0M }
            };

            var grouped = dt.AsEnumerable()
                .GroupBy(row =>
                {
                    int month = Convert.ToDateTime(row["NgayChi"]).Month;
                    if (month >= 1 && month <= 3) return "Quý 1";
                    if (month >= 4 && month <= 6) return "Quý 2";
                    if (month >= 7 && month <= 9) return "Quý 3";
                    return "Quý 4";
                })
                .Select(g => new { Quy = g.Key, TongTien = g.Sum(r => r.Field<decimal>("SoTien")) });

            foreach (var g in grouped)
                if (quarters.ContainsKey(g.Quy)) quarters[g.Quy] = g.TongTien;

            foreach (var q in new[] { "Quý 1", "Quý 2", "Quý 3", "Quý 4" })
            {
                decimal value = quarters[q];
                double valueMillion = (double)(value / 1000000M);
                int idx = series.Points.AddXY(q, valueMillion);
                series.Points[idx].Label = value == 0 ? "0" : (value / 1000000M).ToString("0.##") + " triệu";
            }

            chart3.Series.Add(series);
            if (chart3.ChartAreas.Count > 0)
                chart3.ChartAreas[0].AxisY.LabelStyle.Format = "N1";
            if (chart3.Legends.Count > 0) chart3.Legends[0].Enabled = false;
        }

        // ===== CHART4: XU HƯỚNG THEO THÁNG (LINE) =====
        private void LoadMonthlyTrendChart(DataTable dt)
        {
            chart4.Series.Clear();

            if (chart4.ChartAreas.Count == 0) chart4.ChartAreas.Add(new ChartArea("Default"));
            var area = chart4.ChartAreas[0];
            area.AxisX.Title = "Tháng";
            area.AxisY.Title = "Tổng chi";
            area.AxisX.Interval = 1;
            chart4.Titles.Clear();
            chart4.Titles.Add("Xu hướng chi tiêu theo tháng (" + DateTime.Now.Year + ")");

            Series series = new Series("Chi tiêu tháng");
            series.ChartType = SeriesChartType.Line;
            series.BorderWidth = 2;
            series.MarkerStyle = MarkerStyle.Circle;
            series.MarkerSize = 6;
            series.IsValueShownAsLabel = true;

            int currentYear = DateTime.Now.Year;

            var dtThisYear = dt.AsEnumerable()
                .Where(r => Convert.ToDateTime(r["NgayChi"]).Year == currentYear)
                .CopyToDataTableOrEmpty();

            var monthlyData = dtThisYear.AsEnumerable()
                .GroupBy(r => Convert.ToDateTime(r["NgayChi"]).Month)
                .Select(g => new { Month = g.Key, Total = g.Sum(r => r.Field<decimal>("SoTien")) })
                .ToDictionary(x => x.Month, x => x.Total);

            for (int m = 1; m <= 12; m++)
            {
                decimal value = monthlyData.ContainsKey(m) ? monthlyData[m] : 0M;
                string label = FormatSmartMoney(value);
                int idx = series.Points.AddXY(m, (double)value);
                series.Points[idx].Label = label;
            }

            chart4.Series.Add(series);
        }

        private string FormatSmartMoney(decimal money)
        {
            if (money >= 1000000M)
                return (money / 1000000M).ToString("0.##") + " triệu";
            else if (money >= 1000M)
                return (money / 1000M).ToString("0.##") + " nghìn";
            else
                return money.ToString("0") + " đ";
        }

        // ===== DETAIL TABLE =====
        private void LoadDetailTable(DataTable dt)
        {
            DataTable disp = new DataTable();
            disp.Columns.Add("MaLoai", typeof(int));
            disp.Columns.Add("NgayChi", typeof(DateTime));
            disp.Columns.Add("SoTien", typeof(string));

            foreach (DataRow r in dt.Rows)
            {
                int maLoai = Convert.ToInt32(r["MaLoai"]);
                DateTime ngay = Convert.ToDateTime(r["NgayChi"]);
                decimal tien = r.Field<decimal>("SoTien");
                disp.Rows.Add(maLoai, ngay, FormatMoney(tien));
            }

            dataGridView1.DataSource = disp;

            if (dataGridView1.Columns["MaLoai"] != null) dataGridView1.Columns["MaLoai"].HeaderText = "Mã loại";
            if (dataGridView1.Columns["NgayChi"] != null) dataGridView1.Columns["NgayChi"].HeaderText = "Ngày chi";
            if (dataGridView1.Columns["SoTien"] != null) dataGridView1.Columns["SoTien"].HeaderText = "Số tiền";

            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }
    }

    static class DataTableExtensions
    {
        public static DataTable CopyToDataTableOrEmpty(this IEnumerable<DataRow> rows)
        {
            if (rows == null) return new DataTable();
            var rowList = rows.ToList();
            if (rowList.Count == 0) return new DataTable();
            return rowList.CopyToDataTable();
        }
    }
}
