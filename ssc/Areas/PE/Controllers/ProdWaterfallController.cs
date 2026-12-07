using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using MongoDB.Bson;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ssc.Areas.PE.Models;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.IO;

namespace ssc.Areas.PE.Controllers
{

    [Route("api/pe/[controller]")]
    [ApiController]
    public class ProdWaterfallController : ControllerBase
    {
        private readonly IMongoCollection<ProdWaterfall> _prod_waterfall;
        private readonly IMongoCollection<ProdWaterfallKategori> _kategori;
        private readonly IMongoCollection<Daily> _daily;
        private readonly IMongoCollection<Production> _production;


        private static readonly ProdWaterfallKategori[] DefaultKategori = new[]
        {
            new ProdWaterfallKategori { code = "A", name = "ARLIFT ISSUES AND FLUCTUATION", order = 1 },
            new ProdWaterfallKategori { code = "B", name = "WC RELATED", order = 2 },
            new ProdWaterfallKategori { code = "C", name = "OTHER"                      , order = 3 },
        };

        public ProdWaterfallController(IPEDatabaseSettings settings)
        {
            var client = new MongoClient(settings.ConnectionString);
            var database = client.GetDatabase(settings.DatabaseName);
            _prod_waterfall = database.GetCollection<ProdWaterfall>("prod_waterfall");
            _kategori = database.GetCollection<ProdWaterfallKategori>("prod_waterfall_kategori");
            _daily = DailyCommon._daily;
            _production = DailyCommon._production;
        }



        [Authorize("PeProdWaterfall Read")]
        [HttpGet]
        public ActionResult Get(
            DateTime? start_date = null,
            DateTime? end_date = null,
            String sort = "kategori",
            String order = "asc",
            int page = 0,
            int pagesize = 50,
            String filter = "",
            String columnfilter = "",
            string mode = "",
            DateTime? period2_start_date = null,
            DateTime? period2_end_date = null)
        {
            FilterDefinition<ProdWaterfall> xfilter = PeriodFilter(
                start_date, end_date, period2_start_date, period2_end_date);  //membatasi data berdasarkan periode
            FilterDefinition<ProdWaterfall> xcolfilter;

            if (!String.IsNullOrWhiteSpace(filter))
            {
                filter = filter.ToLower();
                xfilter = xfilter & (
                    Builders<ProdWaterfall>.Filter.Regex(t => t.well, new BsonRegularExpression(filter, "i")) |
                    Builders<ProdWaterfall>.Filter.Regex(t => t.kategori, new BsonRegularExpression(filter, "i")) |
                    Builders<ProdWaterfall>.Filter.Regex(t => t.remarks, new BsonRegularExpression(filter, "i"))
                );
            }

            if (!String.IsNullOrWhiteSpace(columnfilter))
            {
                xcolfilter = Builders<ProdWaterfall>.Filter.Ne("a", "b");
                ProdWaterfallList colfilter = JsonConvert.DeserializeObject<ProdWaterfallList>(columnfilter);

                if (colfilter.well?.ToList().Count(c => !(c is JObject)) > 0)
                    xcolfilter = xcolfilter & Builders<ProdWaterfall>.Filter.Or(colfilter.well.ToList().Where(c => !(c is JObject)).Select(c => Builders<ProdWaterfall>.Filter.Regex(t => t.well, new BsonRegularExpression((string)c, "i"))));

                if (colfilter.kategori?.ToList().Count(c => !(c is JObject)) > 0)
                    xcolfilter = xcolfilter & Builders<ProdWaterfall>.Filter.Or(colfilter.kategori.ToList().Where(c => !(c is JObject)).Select(c => Builders<ProdWaterfall>.Filter.Regex(t => t.kategori, new BsonRegularExpression((string)c, "i"))));

                if (colfilter.remarks?.ToList().Count(c => !(c is JObject)) > 0)
                    xcolfilter = xcolfilter & Builders<ProdWaterfall>.Filter.Or(colfilter.remarks.ToList().Where(c => !(c is JObject)).Select(c => Builders<ProdWaterfall>.Filter.Regex(t => t.remarks, new BsonRegularExpression((string)c, "i"))));

                if (colfilter.delta_prod?.ToList().Count(c => !(c is JObject)) > 0)
                    xcolfilter = xcolfilter & Builders<ProdWaterfall>.Filter.Or(colfilter.delta_prod.ToList().Where(c => !(c is JObject)).Select(c => Builders<ProdWaterfall>.Filter.Eq(t => t.delta_prod, Convert.ToDecimal(c))));

                xfilter = xfilter & xcolfilter;
            }

            var _items = _prod_waterfall.Find(xfilter, new FindOptions() { Collation = new Collation("en_US", numericOrdering: true) });
            var total_count = _items.CountDocuments();

            switch (sort)
            {
                case "well": _items = (order == "asc") ? _items.SortBy(t => t.well) : _items.SortByDescending(t => t.well); break;
                case "kategori": _items = (order == "asc") ? _items.SortBy(t => t.kategori).ThenBy(t => t.well) : _items.SortByDescending(t => t.kategori).ThenBy(t => t.well); break;
                case "delta_prod": _items = (order == "asc") ? _items.SortBy(t => t.delta_prod) : _items.SortByDescending(t => t.delta_prod); break;
                case "remarks": _items = (order == "asc") ? _items.SortBy(t => t.remarks) : _items.SortByDescending(t => t.remarks); break;
                default: _items = (order == "asc") ? _items.SortBy(t => t.kategori).ThenBy(t => t.well) : _items.SortByDescending(t => t.kategori).ThenBy(t => t.well); break;
            }

            if (mode == "excel")
            {
                return GetExcel(_items.ToList(), start_date, end_date);
            }

            if (!String.IsNullOrWhiteSpace(mode))
            {
                dynamic res;
                switch (mode)
                {
                    case "delta_prod":
                        res = _prod_waterfall.Distinct<decimal?>(mode, xfilter).ToEnumerable().OrderBy(t => t).ToList();
                        break;
                    default:
                        res = _prod_waterfall.Distinct<string>(mode, xfilter).ToEnumerable().Where(t => !String.IsNullOrEmpty(t)).OrderBy(t => t).ToList();
                        break;
                }

                return new JsonResult(new
                {
                    total_count = total_count,
                    incomplete_result = false,
                    items = res,
                })
                {
                    StatusCode = StatusCodes.Status200OK
                };
            }

            var items = _items.Skip(page * pagesize).Limit(pagesize).ToList();

            // Total per kategori dari seluruh hasil filter (tanpa paging), dipakai
            // sebagai baris header kategori di tabel halaman list.
            var master = EnsureKategori();
            var categories = _prod_waterfall
                .Find(xfilter)
                .Project<ProdWaterfall>(Builders<ProdWaterfall>.Projection
                    .Include(t => t.kategori)
                    .Include(t => t.delta_prod))
                .ToList()
                .GroupBy(t => t.kategori ?? "")
                .Select(g => new
                {
                    kategori = g.Key,
                    label = LabelOf(master, g.Key),
                    delta_prod = g.Sum(t => t.delta_prod ?? 0),
                    well_count = g.Count(),
                })
                .OrderBy(g => OrderOf(master, g.kategori))
                .ToList();

            return new JsonResult(new
            {
                total_count = total_count,
                incomplete_result = false,
                categories = categories,
                items = items,
            })
            {
                StatusCode = StatusCodes.Status200OK
            };
        }

        // ------------------------------------------------------------------
        // GET: data untuk halaman chart (rata-rata dua periode + delta per kategori)
        // ------------------------------------------------------------------

        [Authorize("PeProdWaterfall Read")]
        [HttpGet("Chart")]
        public ActionResult GetChart(
            DateTime? start_date = null,
            DateTime? end_date = null,
            DateTime? period2_start_date = null,
            DateTime? period2_end_date = null)
        {
            var hasPeriod2 = period2_start_date.HasValue && period2_end_date.HasValue;

            if (!IsValidPeriod(start_date, end_date) ||
                (hasPeriod2 && !IsValidPeriod(period2_start_date, period2_end_date)))
                return BadRequest(new { message = "Tanggal periode tidak valid." });

            var master = EnsureKategori();
            var filter = PeriodFilter(start_date, end_date, period2_start_date, period2_end_date);
            if (!hasPeriod2)
                // mode 1 rentang: hanya data yang memang dibuat tanpa Periode 2
                filter = filter & Builders<ProdWaterfall>.Filter.Eq(t => t.period2_start_date, null);

            var items = _prod_waterfall.Find(filter).ToList();


            var categories = items
                .GroupBy(t => t.kategori ?? "")
                .Select(g => new
                {
                    kategori = g.Key,
                    label = LabelOf(master, g.Key),
                    delta_prod = g.Sum(t => t.delta_prod ?? 0),
                    well_count = g.Count(),
                })
                .OrderBy(g => OrderOf(master, g.kategori))
                .ToList();

            var total_start = hasPeriod2
                ? AverageDailyOperation(start_date, end_date)
                : DailyOperation(start_date);
            var total_end = hasPeriod2
                ? AverageDailyOperation(period2_start_date, period2_end_date)
                : DailyOperation(end_date);
            var explained = categories.Sum(c => c.delta_prod);

            var breakdown = items
                .OrderBy(t => OrderOf(master, t.kategori))
                .ThenBy(t => t.well)
                .Select(t => new
                {
                    t._id,
                    t.kategori,
                    label = LabelOf(master, t.kategori),
                    t.well,
                    t.delta_prod,
                    t.remarks,
                })
                .ToList();

            return Ok(new
            {
                start_date = start_date,
                end_date = end_date,
                period2_start_date = period2_start_date,
                period2_end_date = period2_end_date,
                total_start = total_start,
                total_end = total_end,
                // selisih yang tidak dijelaskan kategori terpilih (mis. sumur lain
                // yang tidak dimasukkan ke breakdown)
                others = (total_end - total_start) - explained,
                categories = categories.Select(c => new
                {
                    c.kategori,
                    c.label,
                    c.delta_prod,
                    c.well_count,
                }),
                items = breakdown,
            });
        }



        [Authorize("PeProdWaterfall Read")]
        [HttpGet("Wells")]
        public ActionResult GetWells(
            DateTime? start_date = null,
            DateTime? end_date = null,
            DateTime? period2_start_date = null,
            DateTime? period2_end_date = null)
        {

            var validPeriod1 = IsValidPeriod(start_date, end_date);
            var noPeriod2 = !period2_start_date.HasValue && !period2_end_date.HasValue;
            var validPeriod2 = IsValidPeriod(period2_start_date, period2_end_date);

            var twoRange = validPeriod1 && validPeriod2;
            var singleRange = validPeriod1 && noPeriod2;

            var empty = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

            // mode 2 rentang: rata-rata tiap periode; mode 1 rentang: produksi tanggal start dan end
            var period1 = twoRange ? AverageWellProduction(start_date, end_date)
                        : singleRange ? WellProduction(start_date)
                        : empty;
            var period2 = twoRange ? AverageWellProduction(period2_start_date, period2_end_date)
                        : singleRange ? WellProduction(end_date)
                        : empty;
            // var validPeriod1 = start_date.HasValue && end_date.HasValue &&
            //     start_date.Value.Date <= end_date.Value.Date;
            // var validPeriod2 = period2_start_date.HasValue && period2_end_date.HasValue &&
            //     period2_start_date.Value.Date <= period2_end_date.Value.Date;
            // var validPeriods = validPeriod1 && validPeriod2;
            // var period1 = validPeriods
            //     ? AverageWellProduction(start_date, end_date)
            //     : new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            // var period2 = validPeriods
            //     ? AverageWellProduction(period2_start_date, period2_end_date)
            //     : new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            // var added = validPeriod1
            //     ? new HashSet<string>(
            //         _prod_waterfall.Find(PeriodFilter(start_date, end_date))
            //             .ToList()
            //             .Select(t => t.well ?? ""),
            //         StringComparer.OrdinalIgnoreCase)
            //     : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var added = (twoRange || singleRange)
                ? new HashSet<string>(
                    _prod_waterfall.Find(PeriodFilter(start_date, end_date, period2_start_date, period2_end_date))
                        .ToList()
                        .Select(t => t.well ?? ""),
                    StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var wells = DailyWells()
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .Select(w =>
                {
                    var average1 = period1.ContainsKey(w) ? period1[w] : 0m;
                    var average2 = period2.ContainsKey(w) ? period2[w] : 0m;
                    return new
                    {
                        well = w,
                        average_net_period1 = average1,
                        average_net_period2 = average2,
                        delta_prod = average2 - average1,
                        added = added.Contains(w),
                    };
                })
                .ToList();

            return Ok(new { items = wells });
        }



        [Authorize("PeProdWaterfall Read")]
        [HttpGet("Kategori")]
        public ActionResult GetKategori()
        {
            return Ok(new { items = EnsureKategori() });
        }

        [Authorize("PeProdWaterfall Add")]
        [HttpPost("Kategori")]
        public ActionResult PostKategori([FromBody] ProdWaterfallKategori kategori)
        {
            if (kategori == null ||
                String.IsNullOrWhiteSpace(kategori.code) ||
                String.IsNullOrWhiteSpace(kategori.name))
                return BadRequest(new { message = "Kode dan nama kategori wajib diisi." });

            var code = kategori.code.Trim().ToUpperInvariant();
            var name = kategori.name.Trim();
            if (code.Length > 10 || name.Length > 100)
                return BadRequest(new { message = "Kode maksimal 10 karakter dan nama maksimal 100 karakter." });

            var categories = EnsureKategori();
            if (categories.Any(t => String.Equals(t.code, code, StringComparison.OrdinalIgnoreCase)))
                return Conflict(new { message = "Kode kategori sudah digunakan." });

            var created = new ProdWaterfallKategori
            {
                code = code,
                name = name,
                order = categories.Count == 0 ? 1 : categories.Max(t => t.order) + 1
            };
            _kategori.InsertOne(created);

            return Ok(new { item = created });
        }



        [Authorize("PeProdWaterfall Add")]
        [HttpPost]
        public ActionResult Post([FromBody] ProdWaterfall[] items)
        {
            if (items == null || items.Length == 0)
                return BadRequest(new { message = "No items provided" });

            var created = 0;
            var skipped = new List<string>();

            // Produksi per sumur dihitung sekali untuk seluruh item.
            var hasPeriod2 = items[0].period2_start_date.HasValue && items[0].period2_end_date.HasValue;
            var before = hasPeriod2
                ? AverageWellProduction(items[0].start_date, items[0].end_date)
                : WellProduction(items[0].start_date);
            var after = hasPeriod2
                ? AverageWellProduction(items[0].period2_start_date, items[0].period2_end_date)
                : WellProduction(items[0].end_date);

            foreach (var item in items)
            {
                if (String.IsNullOrWhiteSpace(item.well))
                    continue;

                // satu sumur hanya boleh muncul sekali per periode, kategori juga harus sama untuk cek exists
                var exists = _prod_waterfall.Find(
                    PeriodFilter(item.start_date, item.end_date, item.period2_start_date, item.period2_end_date) &
                    Builders<ProdWaterfall>.Filter.Eq(t => t.well, item.well) &
                    Builders<ProdWaterfall>.Filter.Eq(t => t.kategori, item.kategori)
                ).FirstOrDefault();

                if (exists != null)
                {
                    skipped.Add(item.well);
                    continue;
                }

                if (!item.delta_prod.HasValue)
                {
                    var b = before.ContainsKey(item.well) ? before[item.well] : 0m;
                    var a = after.ContainsKey(item.well) ? after[item.well] : 0m;
                    item.delta_prod = a - b;
                }

                item.created_by = User?.Identity?.Name;
                item.created_date = DateTime.Now;
                _prod_waterfall.InsertOne(item);
                created++;
            }

            return Ok(new { created_count = created, skipped = skipped });
        }

        [Authorize("PeProdWaterfall Edit")]
        [HttpPatch("{id}")]
        public ActionResult Patch(string id, [FromBody] ProdWaterfall item)
        {
            var filter = Builders<ProdWaterfall>.Filter.Eq(t => t._id, id);
            var existing = _prod_waterfall.Find(filter).FirstOrDefault();
            if (existing == null)
            {
                return NotFound(new { message = "Item not found" });
            }

            var update = Builders<ProdWaterfall>.Update
                .Set(t => t.kategori, item.kategori)
                .Set(t => t.well, item.well)
                .Set(t => t.delta_prod, item.delta_prod)
                .Set(t => t.remarks, item.remarks)
                .Set(t => t.updated_by, User?.Identity?.Name)
                .Set(t => t.updated_date, DateTime.Now);

            _prod_waterfall.UpdateOne(filter, update);

            return Ok(new { message = "Item updated successfully" });
        }

        [Authorize("PeProdWaterfall Delete")]
        [HttpDelete]
        public ActionResult Delete([Microsoft.AspNetCore.Mvc.FromBody] string[] _ids)
        {
            var id_values = BulkDelete.ToIdValues(_ids);
            var result = _prod_waterfall.DeleteMany(Builders<ProdWaterfall>.Filter.In("_id", id_values));
            return new JsonResult(new
            {
                deleted_count = result.DeletedCount
            })
            {
                StatusCode = StatusCodes.Status200OK
            };
        }


        /// <summary>Filter periode; tanggal yang tidak dikirim diabaikan.</summary>
        private static FilterDefinition<ProdWaterfall> PeriodFilter(
            DateTime? start,
            DateTime? end,
            DateTime? period2Start = null,
            DateTime? period2End = null)
        {
            var filter = Builders<ProdWaterfall>.Filter.Ne("a", "b");
            if (start.HasValue) filter = filter & SameDay(t => t.start_date, start.Value);
            if (end.HasValue) filter = filter & SameDay(t => t.end_date, end.Value);
            if (period2Start.HasValue) filter = filter & SameDay(t => t.period2_start_date, period2Start.Value);
            else if (start.HasValue) filter = filter & Builders<ProdWaterfall>.Filter.Eq(t => t.period2_start_date, (DateTime?)null);
            if (period2End.HasValue) filter = filter & SameDay(t => t.period2_end_date, period2End.Value);
            else if (start.HasValue) filter = filter & Builders<ProdWaterfall>.Filter.Eq(t => t.period2_end_date, (DateTime?)null);

            return filter;
        }

        /// <summary>Cocokkan tanggalnya saja (jam diabaikan): field >= tanggal 00:00 dan &lt; besoknya.</summary>
        private static FilterDefinition<ProdWaterfall> SameDay(System.Linq.Expressions.Expression<Func<ProdWaterfall, DateTime?>> field, DateTime date)
        {
            var day = (date.Kind == DateTimeKind.Utc ? date.ToLocalTime() : date).Date;
            return Builders<ProdWaterfall>.Filter.Gte(field, (DateTime?)day) &
                   Builders<ProdWaterfall>.Filter.Lt(field, (DateTime?)day.AddDays(1));
        }

        private static bool IsValidPeriod(DateTime? start, DateTime? end)
        {
            return start.HasValue && end.HasValue && start.Value.Date <= end.Value.Date;
        }

        /// <summary>Produksi net (BOPD) per sumur pada satu tanggal.</summary>
        private Dictionary<string, decimal> WellProduction(DateTime? date)
        {
            var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            if (!date.HasValue)
                return result;

            var items = _daily.Find(r => r.date == date)
                .Project<Daily>(DailyCommon._fields_daily)
                .ToList();

            foreach (var item in items)
            {
                if (String.IsNullOrWhiteSpace(item.well))
                    continue;

                result[item.well] = result.ContainsKey(item.well)
                    ? result[item.well] + (item.fig_curr_net ?? 0)
                    : (item.fig_curr_net ?? 0);
            }

            return result;
        }

        /// <summary>Rata-rata net harian per sumur pada rentang tanggal inklusif.</summary>
        private Dictionary<string, decimal> AverageWellProduction(DateTime? start_date, DateTime? end_date)
        {
            var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            if (!start_date.HasValue || !end_date.HasValue ||
                start_date.Value.Date > end_date.Value.Date)
                return result;

            var start = start_date.Value;
            var endExclusive = end_date.Value.AddDays(1);
            var items = _daily.Find(r => r.date >= start && r.date < endExclusive)
                .Project<Daily>(DailyCommon._fields_daily)
                .ToList()
                .Where(t => !String.IsNullOrWhiteSpace(t.well) && t.date.HasValue);

            foreach (var well in items.GroupBy(t => t.well, StringComparer.OrdinalIgnoreCase))
            {
                var dailyNet = well
                    .GroupBy(t => t.date.Value.Date)
                    .Select(day => day.Sum(t => t.fig_curr_net ?? 0m));
                result[well.Key] = dailyNet.Average();
            }

            return result;
        }

        private decimal DailyOperation(DateTime? date)
        {
            if (!date.HasValue)
                return 0m;

            var dayStart = date.Value.Date;
            var dayEnd = dayStart.AddDays(1);
            return _production.Find(t => t.date >= dayStart && t.date < dayEnd)
                .Project<Production>(DailyCommon._fields_production)
                .ToList()
                .Sum(t => t.operation ?? 0m);
        }

        private decimal AverageDailyOperation(DateTime? start_date, DateTime? end_date)
        {
            if (!start_date.HasValue || !end_date.HasValue ||
                start_date.Value.Date > end_date.Value.Date)
                return 0m;

            var start = start_date.Value;
            var endExclusive = end_date.Value.AddDays(1);
            var dailyOperations = _production.Find(t => t.date >= start && t.date < endExclusive)
                .Project<Production>(DailyCommon._fields_production)
                .ToList()
                .Where(t => t.date.HasValue)
                .GroupBy(t => t.date.Value.Date)
                .Select(day => day.Sum(t => t.operation ?? 0m))
                .ToList();

            return dailyOperations.Count == 0 ? 0m : dailyOperations.Average();
        }


        private List<string> DailyWells()
        {
            return _daily.Distinct<string>("well", Builders<Daily>.Filter.Ne(t => t.well, null))
                .ToEnumerable()
                .Where(t => !String.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Ambil kategori master; isi dengan kategori bawaan bila masih kosong.</summary>
        private List<ProdWaterfallKategori> EnsureKategori()
        {
            if (_kategori.CountDocuments(Builders<ProdWaterfallKategori>.Filter.Ne("a", "b")) == 0)
            {
                _kategori.InsertMany(DefaultKategori);
            }

            return _kategori.Find(Builders<ProdWaterfallKategori>.Filter.Ne("a", "b"))
                .SortBy(t => t.order)
                .ToList();
        }

        private static string LabelOf(List<ProdWaterfallKategori> master, string code)
        {
            var kategori = master.FirstOrDefault(k => k.code == code);
            if (kategori == null)
                return String.IsNullOrWhiteSpace(code) ? "(tanpa kategori)" : code;

            return kategori.code + ". " + kategori.name;
        }

        private static int OrderOf(List<ProdWaterfallKategori> master, string code)
        {
            var kategori = master.FirstOrDefault(k => k.code == code);
            return kategori == null ? int.MaxValue : kategori.order;
        }

        private ActionResult GetExcel(List<ProdWaterfall> items, DateTime? start_date, DateTime? end_date)
        {
            var master = EnsureKategori();
            var workbook = new ExcelPackage();
            var ws = workbook.Workbook.Worksheets.Add("Waterfall");

            ws.Cells[1, 1].Value = "Production Waterfall";
            ws.Cells[1, 1, 1, 5].Merge = true;
            ws.Cells[1, 1].Style.Font.Bold = true;
            ws.Cells[1, 1].Style.Font.Size = 14;

            ws.Cells[2, 1].Value = (start_date.HasValue ? start_date.Value.ToString("d-MMM-yy") : "-")
                + " - "
                + (end_date.HasValue ? end_date.Value.ToString("d-MMM-yy") : "-");
            ws.Cells[2, 1, 2, 5].Merge = true;

            string[] headers = { "No", "Kategori", "Sumur", "Delta Prod (BOPD)", "Remarks" };
            for (int i = 0; i < headers.Length; i++)
            {
                ws.Cells[4, i + 1].Value = headers[i];
            }

            // baris header kategori
            int row = 5;
            foreach (var group in items.GroupBy(t => t.kategori ?? "").OrderBy(g => OrderOf(master, g.Key)))
            {
                ws.Cells[row, 1].Value = LabelOf(master, group.Key);
                ws.Cells[row, 1, row, 5].Merge = true;
                ws.Cells[row, 1].Style.Font.Bold = true;
                row++;

                int no = 1;
                foreach (var item in group.OrderBy(t => t.well))
                {
                    ws.Cells[row, 1].Value = no++;
                    ws.Cells[row, 2].Value = LabelOf(master, item.kategori);
                    ws.Cells[row, 3].Value = item.well;
                    ws.Cells[row, 4].Value = item.delta_prod;
                    ws.Cells[row, 5].Value = item.remarks;
                    row++;
                }

                ws.Cells[row, 3].Value = "Total";
                ws.Cells[row, 4].Value = group.Sum(t => t.delta_prod ?? 0);
                ws.Cells[row, 3, row, 4].Style.Font.Bold = true;
                row++;
            }

            ws.Cells[4, 1, Math.Max(row - 1, 4), 5].Style.VerticalAlignment = ExcelVerticalAlignment.Top;
            ws.Cells[4, 1, 4, 5].Style.Font.Bold = true;
            ws.Cells[4, 1, 4, 5].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[5, 4, Math.Max(row - 1, 5), 4].Style.Numberformat.Format = "#,###.0";
            ws.Column(1).Width = 6;
            ws.Column(2).Width = 34;
            ws.Column(3).Width = 16;
            ws.Column(4).Width = 18;
            ws.Column(5).Width = 50;

            var memoryStream = new MemoryStream(workbook.GetAsByteArray());
            memoryStream.Position = 0;
            return File(memoryStream, "application/vnd.ms-excel", "Waterfall.xlsx");
        }
    }
}
