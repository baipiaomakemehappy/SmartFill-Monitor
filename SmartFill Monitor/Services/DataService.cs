using SmartFill_Monitor.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CsvHelper;
using System.IO;
using System.Globalization;

namespace SmartFill_Monitor.Services
{
    public static class DataService
    {
        public static async Task SaveProductionRecordAsync(ProductionRecord record)
        {
            await DBProvider.Fsql.Insert(record).ExecuteAffrowsAsync();
        }

        public static async Task<List<ProductionRecord>> QueryRecordAsync(DateTime start,DateTime end)
        {
            return await DBProvider.Fsql.Select<ProductionRecord>()
                .Where(r => r.Time >= start && r.Time <= end)
                .ToListAsync();
        }

        public static async Task ExportToCsvAsync(List<ProductionRecord> records,string fillPath)
        {
            await using var writer = new StreamWriter(fillPath);
            await using var csv = new CsvWriter(writer,CultureInfo.InvariantCulture);
            await csv.WriteRecordsAsync(records);

        }
    }
}
