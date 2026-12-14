using System;
using System.Collections.Generic;
using System.Data;
using System.Text;

namespace QuanLyCuaHangBanhMi.Services.Reporting
{
    public sealed class CsvReportExporter : ReportExporterBase
    {
        public override string FormatDisplayName => "Excel CSV";
        public override string FileFilter => L.T("Tệp Excel CSV (*.csv)|*.csv|Tất cả tệp (*.*)|*.*");
        public override string DefaultExtension => ".csv";

        public override string BuildFileContent(
            DataTable dataTable,
            string title,
            string period,
            string branchName,
            Dictionary<string, string>? summaryKpis)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"\"{title.ToUpperInvariant()}\"");
            sb.AppendLine(L.F("\"Thời gian:\",\"{0}\"", EscapeCsv(period)));
            sb.AppendLine(L.F("\"Chi nhánh:\",\"{0}\"", EscapeCsv(branchName)));
            sb.AppendLine(L.F("\"Thời điểm xuất:\",\"{0:dd/MM/yyyy HH:mm:ss}\"", DateTime.Now));
            sb.AppendLine();

            AppendKpiCsv(sb, summaryKpis);

            var colHeaders = new List<string>();
            foreach (DataColumn col in dataTable.Columns)
                colHeaders.Add($"\"{EscapeCsv(L.T(col.ColumnName))}\"");
            sb.AppendLine(string.Join(",", colHeaders));

            foreach (DataRow row in dataTable.Rows)
            {
                var cellValues = new List<string>();
                foreach (DataColumn col in dataTable.Columns)
                    cellValues.Add($"\"{EscapeCsv(FormatCell(row[col]))}\"");
                sb.AppendLine(string.Join(",", cellValues));
            }

            return sb.ToString();
        }
    }
}
