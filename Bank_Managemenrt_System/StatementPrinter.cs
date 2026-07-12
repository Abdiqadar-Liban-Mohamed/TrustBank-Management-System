using System;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Text;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public static class StatementPrinter
    {
        public static void PrintAccountStatement(string accountNumber, string customerName)
        {
            var rows = DataAccess.GetAccountStatement(accountNumber);
            var doc = new PrintDocument();
            var title = $"TrustBank Statement — {customerName} ({accountNumber})";
            var body = BuildText(title, rows);
            var lines = body.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            int lineIndex = 0;

            doc.PrintPage += (s, e) =>
            {
                float y = e.MarginBounds.Top;
                using (var font = new Font("Consolas", 9f))
                {
                    float lineHeight = font.GetHeight(e.Graphics);
                    while (lineIndex < lines.Length)
                    {
                        if (y + lineHeight > e.MarginBounds.Bottom)
                        {
                            e.HasMorePages = true;
                            return;
                        }
                        e.Graphics.DrawString(lines[lineIndex], font, Brushes.Black, e.MarginBounds.Left, y);
                        y += lineHeight;
                        lineIndex++;
                    }
                }
                e.HasMorePages = false;
            };

            using (var dlg = new PrintDialog { Document = doc, UseEXDialog = true })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                    doc.Print();
            }
        }

        public static void SaveAccountStatement(string accountNumber, string customerName)
        {
            var rows = DataAccess.GetAccountStatement(accountNumber);
            var text = BuildText($"TrustBank Statement — {customerName} ({accountNumber})", rows);
            using (var dlg = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt",
                FileName = $"Statement_{accountNumber}_{DateTime.Now:yyyyMMdd}.txt"
            })
            {
                if (dlg.ShowDialog() != DialogResult.OK) return;
                System.IO.File.WriteAllText(dlg.FileName, text, Encoding.UTF8);
                MessageBox.Show("Statement saved:\r\n" + dlg.FileName, "Statement", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string BuildText(string title, DataTable rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(title);
            sb.AppendLine("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine(new string('-', 72));
            sb.AppendLine($"{"Date",-20} {"Type",-12} {"Amount",12} {"Status",-12} Id");
            sb.AppendLine(new string('-', 72));
            foreach (DataRow r in rows.Rows)
            {
                var date = Convert.ToDateTime(r["CreatedAt"]).ToString("yyyy-MM-dd HH:mm");
                var type = r["Type"]?.ToString() ?? "";
                var amount = Convert.ToDecimal(r["Amount"]).ToString("C");
                var status = r["Status"]?.ToString() ?? "";
                var id = r["TransactionId"]?.ToString() ?? "";
                sb.AppendLine($"{date,-20} {type,-12} {amount,12} {status,-12} {id}");
            }
            sb.AppendLine(new string('-', 72));
            sb.AppendLine("TrustBank — Training Edition");
            return sb.ToString();
        }
    }
}
