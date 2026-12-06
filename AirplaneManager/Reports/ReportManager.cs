using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using AirplaneManager.Models;
using log4net;

namespace AirplaneManager.Reports
{
    // Фасад управления формированием и экспортом отчетов в форматах PDF и HTML
    public static class ReportManager
    {
        private static readonly ILog log = LogManager.GetLogger(MethodBase.GetCurrentMethod()?.DeclaringType ?? typeof(ReportManager));

        // Экспорт списка рейсов в PDF-документ (Шаблон 1)
        public static void ExportFlightsToPdf(List<Flight> flights, string outputPath)
        {
            if (flights == null) throw new ArgumentNullException(nameof(flights));
            log.Info($"Запущена генерация отчета в формате PDF: {outputPath}");
            try
            {
                PdfReportBuilder.GenerateFlightsPdfToFile(flights, outputPath);
                log.Info($"Отчет PDF успешно сформирован и сохранен: {outputPath}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при формировании отчета PDF ({outputPath})", ex);
                throw;
            }
        }

        // Экспорт списка рейсов в HTML-документ (Шаблон 2)
        public static void ExportFlightsToHtml(List<Flight> flights, string outputPath)
        {
            if (flights == null) throw new ArgumentNullException(nameof(flights));
            log.Info($"Запущена генерация отчета в формате HTML: {outputPath}");
            try
            {
                HtmlReportBuilder.GenerateFlightsHtmlToFile(flights, outputPath);
                log.Info($"Отчет HTML успешно сформирован и сохранен: {outputPath}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при формировании отчета HTML ({outputPath})", ex);
                throw;
            }
        }

        // Экспорт данных текущей таблицы DataGridView в PDF
        public static void ExportTableToPdf(string tableName, DataGridView grid, string outputPath)
        {
            log.Info($"Запущен экспорт таблицы «{tableName}» в PDF: {outputPath}");
            try
            {
                ExtractGridData(grid, out var headers, out var rows);
                PdfReportBuilder.GenerateGenericTablePdfToFile(tableName, headers, rows, outputPath);
                log.Info($"Таблица «{tableName}» успешно выгружена в PDF: {outputPath}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при экспорте таблицы «{tableName}» в PDF ({outputPath})", ex);
                throw;
            }
        }

        // Экспорт данных текущей таблицы DataGridView в HTML (Шаблон 2)
        public static void ExportTableToHtml(string tableName, DataGridView grid, string outputPath)
        {
            log.Info($"Запущен экспорт таблицы «{tableName}» в HTML: {outputPath}");
            try
            {
                ExtractGridData(grid, out var headers, out var rows);
                HtmlReportBuilder.GenerateGenericTableHtmlToFile(tableName, headers, rows, outputPath);
                log.Info($"Таблица «{tableName}» успешно выгружена в HTML: {outputPath}");
            }
            catch (Exception ex)
            {
                log.Error($"Ошибка при экспорте таблицы «{tableName}» в HTML ({outputPath})", ex);
                throw;
            }
        }

        // Извлечение видимых заголовков и значений ячеек из DataGridView
        private static void ExtractGridData(DataGridView grid, out List<string> headers, out List<List<string>> rows)
        {
            headers = new List<string>();
            var visibleColIndices = new List<int>();

            for (int i = 0; i < grid.Columns.Count; i++)
            {
                var col = grid.Columns[i];
                if (col.Visible)
                {
                    headers.Add(string.IsNullOrWhiteSpace(col.HeaderText) ? col.Name : col.HeaderText);
                    visibleColIndices.Add(i);
                }
            }

            rows = new List<List<string>>();
            foreach (DataGridViewRow dgvRow in grid.Rows)
            {
                if (dgvRow.IsNewRow) continue;

                var rowValues = new List<string>();
                foreach (int colIdx in visibleColIndices)
                {
                    var val = dgvRow.Cells[colIdx].Value;
                    rowValues.Add(val?.ToString() ?? "");
                }
                rows.Add(rowValues);
            }
        }
    }
}
