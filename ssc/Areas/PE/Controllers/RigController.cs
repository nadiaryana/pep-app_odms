using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using Newtonsoft.Json.Linq;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using ssc.Areas.PE.Models;

namespace ssc.Areas.PE.Controllers
{
    [Route("api/pe/[controller]")]
    [ApiController]
    public class RigVisitController : ControllerBase
    {
        private readonly IMongoCollection<RigVisit> _rigvisit;
        private readonly IMongoCollection<RigVisitTmp> _rigvisit_tmp;
        private readonly IMongoCollection<Daily> _daily;

        public RigVisitController(IPEDatabaseSettings settings)
        {
            var client = new MongoClient(settings.ConnectionString);
            var database = client.GetDatabase("pe");
            _rigvisit = database.GetCollection<RigVisit>("rigvisit");
            _rigvisit_tmp = database.GetCollection<RigVisitTmp>("rigvisit_tmp");
            _daily = database.GetCollection<Daily>("daily");
        }

        [Authorize("PeRigVisit Read")]
        [HttpGet]
        public ActionResult Get(string sort = "well", string order = "asc", int page = 0, int pagesize = 50,
            string filter = "", string columnfilter = "", string mode = "")
        {
            var filterDefinition = GetFilter(filter, columnfilter);
            var findOptions = new FindOptions { Collation = new Collation("en_US", numericOrdering: true) };
            var items = _rigvisit.Find(filterDefinition, findOptions);

            var sortProperty = typeof(RigVisit).GetProperty(sort, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (sortProperty != null)
            {
                items = order == "desc"
                    ? items.Sort(Builders<RigVisit>.Sort.Descending(sortProperty.Name))
                    : items.Sort(Builders<RigVisit>.Sort.Ascending(sortProperty.Name));
            }

            var totalCount = _rigvisit.CountDocuments(filterDefinition);

            if (mode == "excel")
            {
                return GetExcel(items.Project<RigVisit>(Builders<RigVisit>.Projection.Include("_id")).ToList());
            }

            if (!string.IsNullOrWhiteSpace(mode) && mode != "excel")
            {
                return Ok(new { items = GetDistinctValues(mode, filterDefinition) });
            }

            var pagedItems = items.Skip(page * pagesize).Limit(pagesize).ToList();
            return Ok(new
            {
                total_count = totalCount,
                incomplete_result = false,
                items = pagedItems
            });
        }

        [Authorize("PeRigVisit Add")]
        [HttpGet("Wells")]
        public ActionResult GetWells()
        {
            var wells = _daily.Distinct<string>("well", Builders<Daily>.Filter.Ne(t => t.well, null))
                .ToEnumerable()
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(t => t, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return Ok(new { items = wells });
        }

        [Authorize("PeRigVisit Add")]
        [HttpGet("Daily")]
        public ActionResult GetDaily(string well)
        {
            if (string.IsNullOrWhiteSpace(well))
                return BadRequest(new { message = "Well is required" });

            var wellFilter = Builders<Daily>.Filter.Regex(
                t => t.well,
                new BsonRegularExpression("^" + Regex.Escape(well.Trim()) + "$", "i"));

            var daily = _daily.Find(wellFilter)
                .SortByDescending(t => t.date)
                .FirstOrDefault();

            if (daily == null)
                return NotFound(new { message = "Daily data not found" });

            return Ok(new
            {
                well = daily.well,
                date = daily.date,
                lifting = daily.ls_method,
                type = daily.ls_brandtype
            });
        }

        [Authorize("PeRigVisit Add")]
        [HttpGet("LastOffDate")]
        public ActionResult GetLastOffDate(string well, string exclude_id = null)
        {
            if (string.IsNullOrWhiteSpace(well))
                return BadRequest(new { message = "Well is required" });

            var last = FindLastOffDate(well, exclude_id);
            return Ok(new
            {
                well = well.Trim(),
                off_date = last?.off_date
            });
        }

        /// <summary>Data rig visit dengan off date terakhir (terbaru) pada sumur yang sama.</summary>
        private RigVisit FindLastOffDate(string well, string excludeId = null)
        {
            var filter = Builders<RigVisit>.Filter.Regex(
                t => t.well,
                new BsonRegularExpression("^" + Regex.Escape(well.Trim()) + "$", "i"));
            filter &= Builders<RigVisit>.Filter.Ne(t => t.off_date, null);

            if (!string.IsNullOrWhiteSpace(excludeId) && ObjectId.TryParse(excludeId, out var oid))
                filter &= Builders<RigVisit>.Filter.Ne(t => t._id, oid.ToString());

            return _rigvisit.Find(filter)
                .SortByDescending(t => t.off_date)
                .FirstOrDefault();
        }

        [Authorize("PeRigVisit Add")]
        [HttpPost]
        public ActionResult Post([FromBody] RigVisit[] items)
        {
            if (items == null || items.Length == 0)
                return BadRequest(new { message = "No items provided" });

            var modifiedCount = 0L;
            var createdCount = 0L;

            foreach (var item in items)
            {
                if (string.IsNullOrWhiteSpace(item.well))
                    return BadRequest(new { message = "Well is required" });

                item._error = null;
                var lastOffDate = FindLastOffDate(item.well)?.off_date;
                var update = GetUpdate(item, lastOffDate);
                var result = _rigvisit.UpdateOne(
                    Builders<RigVisit>.Filter.Eq(t => t.well, item.well),
                    update,
                    new UpdateOptions { IsUpsert = true });

                modifiedCount += result.ModifiedCount;
                if (result.UpsertedId != null)
                    createdCount++;
            }

            return Ok(new
            {
                created_count = createdCount,
                modified_count = modifiedCount,
                total_count = items.Length
            });
        }

        private FilterDefinition<RigVisit> GetFilter(string filter, string columnfilter)
        {
            var result = Builders<RigVisit>.Filter.Empty;

            if (!string.IsNullOrWhiteSpace(filter))
            {
                var filters = typeof(RigVisit).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.PropertyType == typeof(string))
                    .Select(p => Builders<RigVisit>.Filter.Regex(p.Name, new BsonRegularExpression(filter, "i")))
                    .Cast<FilterDefinition<RigVisit>>()
                    .ToList();

                if (filters.Count > 0)
                    result &= Builders<RigVisit>.Filter.Or(filters);
            }

            if (string.IsNullOrWhiteSpace(columnfilter))
                return result;

            var columns = JObject.Parse(columnfilter);
            foreach (var column in columns.Properties())
            {
                var property = typeof(RigVisit).GetProperty(column.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (property == null)
                    continue;

                var values = column.Value as JArray;
                if (values == null)
                    continue;

                var columnFilters = new List<FilterDefinition<RigVisit>>();
                foreach (var value in values)
                {
                    if (value.Type == JTokenType.Object)
                    {
                        var log = value["log"]?.ToString();
                        var opr = value["opr"]?.ToString();
                        var val = value["val"]?.ToString();
                        if (string.IsNullOrWhiteSpace(opr) || val == null)
                            continue;

                        var expression = BuildComparisonExpression(property, opr, val);
                        if (expression != null)
                            columnFilters.Add(expression);
                        continue;
                    }

                    var text = value.ToString();
                    if (string.IsNullOrWhiteSpace(text))
                        continue;

                    if (property.PropertyType == typeof(string))
                    {
                        columnFilters.Add(Builders<RigVisit>.Filter.Regex(property.Name, new BsonRegularExpression(text, "i")));
                    }
                    else if (Nullable.GetUnderlyingType(property.PropertyType) == typeof(DateTime))
                    {
                        if (DateTime.TryParse(text, out var date))
                            columnFilters.Add(Builders<RigVisit>.Filter.Eq(property.Name, date));
                    }
                    else if (Nullable.GetUnderlyingType(property.PropertyType) == typeof(decimal))
                    {
                        if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
                            columnFilters.Add(Builders<RigVisit>.Filter.Eq(property.Name, number));
                    }
                    else if (Nullable.GetUnderlyingType(property.PropertyType) == typeof(bool) || property.PropertyType == typeof(bool))
                    {
                        if (bool.TryParse(text, out var boolean))
                            columnFilters.Add(Builders<RigVisit>.Filter.Eq(property.Name, boolean));
                    }
                }

                if (columnFilters.Count > 0)
                    result &= Builders<RigVisit>.Filter.Or(columnFilters);
            }

            return result;
        }

        private FilterDefinition<RigVisit> BuildComparisonExpression(PropertyInfo property, string opr, string val)
        {
            var underlying = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;

            if (underlying == typeof(DateTime) && DateTime.TryParse(val, out var date))
            {
                if (opr == "gte") return Builders<RigVisit>.Filter.Gte(property.Name, date);
                if (opr == "lte") return Builders<RigVisit>.Filter.Lte(property.Name, date);
                if (opr == "gt") return Builders<RigVisit>.Filter.Gt(property.Name, date);
                if (opr == "lt") return Builders<RigVisit>.Filter.Lt(property.Name, date);
                return Builders<RigVisit>.Filter.Eq(property.Name, date);
            }

            if (underlying == typeof(decimal) && decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var number))
            {
                if (opr == "gte") return Builders<RigVisit>.Filter.Gte(property.Name, number);
                if (opr == "lte") return Builders<RigVisit>.Filter.Lte(property.Name, number);
                if (opr == "gt") return Builders<RigVisit>.Filter.Gt(property.Name, number);
                if (opr == "lt") return Builders<RigVisit>.Filter.Lt(property.Name, number);
                return Builders<RigVisit>.Filter.Eq(property.Name, number);
            }

            if (underlying == typeof(string) && !string.IsNullOrWhiteSpace(val))
                return Builders<RigVisit>.Filter.Regex(property.Name, new BsonRegularExpression(val, "i"));

            return null;
        }

        private List<object> GetDistinctValues(string mode, FilterDefinition<RigVisit> filter)
        {
            var property = typeof(RigVisit).GetProperty(mode, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (property == null)
                return new List<object>();

            return _rigvisit.Find(filter).Project<RigVisit>(Builders<RigVisit>.Projection.Include(property.Name)).ToList()
                .Select(item => property.GetValue(item))
                .Where(value => value != null)
                .Distinct()
                .Cast<object>()
                .OrderBy(value => value?.ToString(), StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        [Authorize("PeRigVisit Read")]
        [HttpGet("Excel")]
        public ActionResult GetExcelFile(string filter = "", string columnfilter = "", string sort = "well", string order = "asc")
        {
            var filterDefinition = GetFilter(filter, columnfilter);
            var items = _rigvisit.Find(filterDefinition);
            var sortProperty = typeof(RigVisit).GetProperty(sort, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (sortProperty != null)
                items = order == "desc"
                    ? items.Sort(Builders<RigVisit>.Sort.Descending(sortProperty.Name))
                    : items.Sort(Builders<RigVisit>.Sort.Ascending(sortProperty.Name));

            return GetExcel(items.ToList());
        }

        private ActionResult GetExcel(List<RigVisit> items)
        {
            var properties = typeof(RigVisit).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.Name != "_id" && p.Name != "_error")
                .ToList();

            var workbook = new ExcelPackage();
            var ws = workbook.Workbook.Worksheets.Add("RigVisit");

            for (var c = 0; c < properties.Count; c++)
            {
                ws.Cells[1, c + 1].Value = properties[c].Name;
                ws.Cells[1, c + 1].Style.Font.Bold = true;
            }

            for (var r = 0; r < items.Count; r++)
            {
                for (var c = 0; c < properties.Count; c++)
                {
                    var value = properties[c].GetValue(items[r]);
                    if (value is DateTime date)
                        ws.Cells[r + 2, c + 1].Value = date;
                    else
                        ws.Cells[r + 2, c + 1].Value = value;
                }
            }

            ws.Cells[ws.Dimension.Address].AutoFitColumns();
            var memoryStream = new MemoryStream(workbook.GetAsByteArray());
            memoryStream.Position = 0;
            return File(memoryStream, "application/vnd.ms-excel", "RigVisit.xlsx");
        }

        private static readonly string[] RigVisitImportFields =
        {
            "well", "install_date", "off_date", "lifting", "type", "downhole", "IsRodRotator",
            "pumping_size", "cap", "off_days", "lifetime", "fig_curr_gross", "fig_curr_net",
            "wc", "pump_eff", "intake", "subm", "remarks", "rig_report",
            "sr_tigaperempat", "sr_tujuhperlapan", "sr_satu", "pprl", "mprl", "mprl_per_prl",
            "pip", "calc_pd", "fillage", "spm", "sl", "rod_failure",
            "at_tiga", "at_tujuh", "at_satu"
        };

        private static readonly Dictionary<string, string> RigVisitColumnAliases =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Well", "well" },
                { "Install Date", "install_date" },
                { "Off Date", "off_date" },
                { "Lifting", "lifting" },
                { "Type", "type" },
                { "Downhole Assembly", "downhole" },
                { "Rod Rotator", "IsRodRotator" },
                { "P_Size", "pumping_size" },
                { "Off Days", "off_days" },
                { "Lifetime", "lifetime" },
                { "Gross", "fig_curr_gross" },
                { "Net", "fig_curr_net" },
                { "WC", "wc" },
                { "Pump Eff", "pump_eff" },
                { "Intake", "intake" },
                { "SUBM", "subm" },
                { "Remarks", "remarks" },
                { "Rig Report", "rig_report" },
                { "SR-3/4", "sr_tigaperempat" },
                { "SR-7/8", "sr_tujuhperlapan" },
                { "SR-1", "sr_satu" },
                { "PPRL", "pprl" },
                { "MPRL", "mprl" },
                { "MPRL/PRL", "mprl_per_prl" },
                { "PIP", "pip" },
                { "Calc PD", "calc_pd" },
                { "Fillage", "fillage" },
                { "SPM", "spm" },
                { "SL", "sl" },
                { "Rod Failure Point", "rod_failure" },
                { "Aus/Tipis SR-3/4", "at_tiga" },
                { "Aus/Tipis SR-7/8", "at_tujuh" },
                { "Aus/Tipis SR-1", "at_satu" }
            };

        private static string ResolveRigVisitField(string header)
        {
            if (string.IsNullOrWhiteSpace(header))
                return null;

            var key = header.Trim();
            if (RigVisitColumnAliases.TryGetValue(key, out var aliased))
                return aliased;

            var normalized = key.Replace(" ", "_");
            return RigVisitImportFields.FirstOrDefault(f =>
                string.Equals(f, key, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(f, normalized, StringComparison.OrdinalIgnoreCase));
        }

        private static object ParseRigVisitValue(object raw, string text, Type underlying)
        {
            if (underlying == typeof(string))
                return text;

            if (underlying == typeof(DateTime))
            {
                if (raw is DateTime date)
                    return date;
                if (raw is double serialDate)
                    return DateTime.FromOADate(serialDate);
                if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                    return parsedDate;
                if (double.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var serial))
                    return DateTime.FromOADate(serial);
                throw new FormatException("Invalid date");
            }

            if (underlying == typeof(decimal))
            {
                if (raw is double doubleValue)
                    return Convert.ToDecimal(doubleValue);
                if (raw is decimal decimalValue)
                    return decimalValue;
                if (raw is int intValue)
                    return (decimal)intValue;
                if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedNumber))
                    return parsedNumber;
                throw new FormatException("Invalid number");
            }

            if (underlying == typeof(bool))
            {
                if (raw is bool boolValue)
                    return boolValue;
                if (bool.TryParse(text, out var parsedBool))
                    return parsedBool;
                if (text == "1" || text.Equals("yes", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (text == "0" || text.Equals("no", StringComparison.OrdinalIgnoreCase))
                    return false;
                throw new FormatException("Invalid boolean");
            }

            return null;
        }

        [Authorize("PeRigVisit Add")]
        [HttpPost("UploadFiles")]
        public async Task<IActionResult> Post(List<IFormFile> files)
        {
            if (files == null || files.Count == 0)
                return BadRequest(new { message = "No file uploaded." });

            var extension = Path.GetExtension(files[0].FileName).ToLowerInvariant();
            if (extension != ".xlsx" && extension != ".xlsm")
                return BadRequest(new { message = "Only .xlsx and .xlsm files are allowed" });

            var filePath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + extension);
            try
            {
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await files[0].CopyToAsync(stream);
                }

                using (var workbook = new ExcelPackage(new FileInfo(filePath)))
                {
                    var ws = workbook.Workbook.Worksheets.FirstOrDefault();
                    if (ws == null)
                        return BadRequest(new { message = "No worksheet found in the file" });

                    var items = new List<RigVisit>();
                    var errorCount = 0;
                    var endRow = ws.Dimension?.End.Row ?? 1;
                    var endColumn = ws.Dimension?.End.Column ?? 1;

                    var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                    for (var c = 1; c <= endColumn; c++)
                    {
                        var field = ResolveRigVisitField(ws.Cells[1, c].Value?.ToString());
                        if (field != null && !columns.ContainsKey(field))
                            columns[field] = c;
                    }

                    if (columns.Count == 0)
                        return BadRequest(new { message = "No valid columns found in the file" });

                    for (var r = 2; r <= endRow; r++)
                    {
                        var row = new RigVisit();
                        var rowError = new RigVisitError();
                        var lastErrorCount = errorCount;
                        var hasValue = false;

                        foreach (var field in RigVisitImportFields)
                        {
                            if (!columns.TryGetValue(field, out var column))
                                continue;

                            var raw = ws.Cells[r, column].Value;
                            if (raw == null || string.IsNullOrWhiteSpace(raw.ToString()))
                                continue;

                            hasValue = true;
                            var text = raw.ToString().Trim();
                            try
                            {
                                var property = typeof(RigVisit).GetProperty(field);
                                if (property == null)
                                    continue;
                                var underlying = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
                                var value = ParseRigVisitValue(raw, text, underlying);
                                if (value != null)
                                    property.SetValue(row, value);
                            }
                            catch
                            {
                                // semua data boleh null, nilai kosong/tidak valid dianggap null
                                continue;
                            }
                        }

                        if (!hasValue)
                            continue;

                        if (string.IsNullOrWhiteSpace(row.well))
                        {
                            rowError.well = new ErrorItem { value = "(Blank)", message = "Blank well is not allowed" };
                            errorCount++;
                        }
                        else
                        {
                            var existing = _rigvisit.Find(Builders<RigVisit>.Filter.Regex(
                                t => t.well,
                                new BsonRegularExpression("^" + Regex.Escape(row.well.Trim()) + "$", "i"))).CountDocuments() > 0;
                            if (existing)
                            {
                                rowError._row = new ErrorItem { value = "warning", message = "Existing row found, data will be replaced" };
                            }

                            // Lifetime = selisih hari mutlak off date - install date
                            row.lifetime = CalcLifetime(row.install_date, row.off_date, row.lifetime);
                            // Off days = selisih hari mutlak install date dengan off date terakhir pada sumur yang sama
                            row.off_days = CalcOffDays(row.install_date, FindLastOffDate(row.well)?.off_date, row.off_days);
                        }

                        if (errorCount > lastErrorCount)
                            rowError._row = new ErrorItem { value = "error", message = "Error found" };

                        row._error = rowError;
                        items.Add(row);
                    }

                    var tmp = new RigVisitTmp
                    {
                        error_count = errorCount,
                        items = items.ToArray()
                    };
                    _rigvisit_tmp.InsertOne(tmp);

                    return Ok(new { _id = tmp._id, error_count = errorCount });
                }
            }
            finally
            {
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);
            }
        }

        [Authorize("PeRigVisit Add")]
        [HttpGet("Tmp")]
        public ActionResult GetTmp(string _id, int page = 0, int pagesize = 50, string mode = "")
        {
            var tmp = _rigvisit_tmp.Find(t => t._id == _id).FirstOrDefault();
            if (tmp == null)
                return NotFound();

            var tmpItems = tmp.items?.ToList() ?? new List<RigVisit>();
            if (mode == "error")
            {
                tmpItems = tmpItems.Where(r => r._error?._row?.value == "error").ToList();
            }
            else if (mode == "warning")
            {
                tmpItems = tmpItems.Where(r => r._error?._row?.value == "warning").ToList();
            }
            else
            {
                tmpItems = tmpItems
                .OrderByDescending(r => r._error._row?.value == "error") // error paling atas
                .ThenByDescending(r => r._error._row?.value == "warning") // lanjut warning
                .ThenByDescending(r => r.install_date) // lalu normal pakai install date
                .ToList();
            }
            int total_count = tmpItems.Count();
            var pagedItems = tmpItems.Skip(page * pagesize).Take(pagesize).ToList();
            return Ok(new
            {
                total_count = total_count,
                error_count = tmp.error_count,
                incomplete_result = false,
                items = pagedItems
            });
        }

        [Authorize("PeRigVisit Add")]
        [HttpGet("SaveData")]
        public ActionResult SaveData(string _id)
        {
            var tmp = _rigvisit_tmp.Find(t => t._id == _id).FirstOrDefault();
            if (tmp == null)
                return NotFound();
            if (tmp.error_count > 0)
                return BadRequest("Cannot save data because errors were found.");

            var items = tmp.items?.ToList() ?? new List<RigVisit>();
            var modifiedCount = 0L;
            var createdCount = 0L;

            foreach (var item in items)
            {
                item._error = null;
                var lastOffDate = FindLastOffDate(item.well)?.off_date;
                var update = GetUpdate(item, lastOffDate);
                var result = _rigvisit.UpdateOne(
                    Builders<RigVisit>.Filter.Eq(t => t.well, item.well),
                    update,
                    new UpdateOptions { IsUpsert = true });

                modifiedCount += result.ModifiedCount;
                if (result.UpsertedId != null)
                    createdCount++;
            }

            _rigvisit_tmp.DeleteOne(t => t._id == _id);
            return Ok(new
            {
                modified_count = modifiedCount,
                created_count = createdCount,
                total_count = items.Count
            });
        }

        [Authorize("PeRigVisit Add")]
        [HttpPatch("{id}")]
        public IActionResult Update(string id, [FromBody] RigVisit payload)
        {
            if (payload == null)
                return BadRequest();

            var lastOffDate = FindLastOffDate(payload.well ?? string.Empty, id)?.off_date;
            var update = GetUpdate(payload, lastOffDate);
            var result = _rigvisit.UpdateOne(Builders<RigVisit>.Filter.Eq(t => t._id, id), update);
            if (result.MatchedCount == 0)
                return NotFound();

            return Ok(new { modified_count = result.ModifiedCount });
        }

        /// <summary>Lifetime dihitung dari selisih hari mutlak off date - install date.</summary>
        private static decimal? CalcLifetime(DateTime? installDate, DateTime? offDate, decimal? fallback)
        {
            if (!installDate.HasValue || !offDate.HasValue)
                return fallback;
            return Math.Abs((decimal)(offDate.Value.Date - installDate.Value.Date).TotalDays);
        }

        /// <summary>Off days dihitung dari selisih hari mutlak install date dengan off date terakhir pada sumur yang sama.</summary>
        private static decimal? CalcOffDays(DateTime? installDate, DateTime? lastOffDate, decimal? fallback)
        {
            if (!installDate.HasValue || !lastOffDate.HasValue)
                return fallback;
            return Math.Abs((decimal)(installDate.Value.Date - lastOffDate.Value.Date).TotalDays);
        }

        private UpdateDefinition<RigVisit> GetUpdate(RigVisit item, DateTime? lastOffDate)
        {
            var update = Builders<RigVisit>.Update
                .Set(t => t.well, item.well)
                .Set(t => t.install_date, item.install_date)
                .Set(t => t.off_date, item.off_date)
                .Set(t => t.lifting, item.lifting)
                .Set(t => t.type, item.type)
                .Set(t => t.downhole, item.downhole)
                .Set(t => t.IsRodRotator, item.IsRodRotator)
                .Set(t => t.pumping_size, item.pumping_size)
                .Set(t => t.cap, item.cap)
                .Set(t => t.off_days, CalcOffDays(item.install_date, lastOffDate, item.off_days))
                .Set(t => t.lifetime, CalcLifetime(item.install_date, item.off_date, item.lifetime))
                .Set(t => t.fig_curr_gross, item.fig_curr_gross)
                .Set(t => t.fig_curr_net, item.fig_curr_net)
                .Set(t => t.wc, item.wc)
                .Set(t => t.pump_eff, item.pump_eff)
                .Set(t => t.intake, item.intake)
                .Set(t => t.subm, item.subm)
                .Set(t => t.remarks, item.remarks)
                .Set(t => t.rig_report, item.rig_report)
                .Set(t => t.sr_tigaperempat, item.sr_tigaperempat)
                .Set(t => t.sr_tujuhperlapan, item.sr_tujuhperlapan)
                .Set(t => t.sr_satu, item.sr_satu)
                .Set(t => t.pprl, item.pprl)
                .Set(t => t.mprl, item.mprl)
                .Set(t => t.mprl_per_prl, item.mprl_per_prl)
                .Set(t => t.pip, item.pip)
                .Set(t => t.calc_pd, item.calc_pd)
                .Set(t => t.fillage, item.fillage)
                .Set(t => t.spm, item.spm)
                .Set(t => t.sl, item.sl)
                .Set(t => t.rod_failure, item.rod_failure)
                .Set(t => t.at_tiga, item.at_tiga)
                .Set(t => t.at_tujuh, item.at_tujuh)
                .Set(t => t.at_satu, item.at_satu)
                .Set(t => t.updated_by, User?.Identity?.Name)
                .Set(t => t.updated_date, DateTime.Now)
                .SetOnInsert(t => t.created_by, User?.Identity?.Name)
                .SetOnInsert(t => t.created_date, DateTime.Now);

            return update;
        }

        [Authorize("PeRigVisit Delete")]
        [HttpDelete]
        public ActionResult Delete([FromBody] string[] _ids)
        {
            var idValues = _ids?.Select(id => ObjectId.TryParse(id, out var oid) ? oid : (object)null)
                .Where(id => id != null).ToList() ?? new List<object>();
            if (idValues.Count == 0)
                return Ok(new { deleted_count = 0L, total_count = 0 });

            var result = _rigvisit.DeleteMany(Builders<RigVisit>.Filter.In("_id", idValues));
            return Ok(new { deleted_count = result.DeletedCount, total_count = idValues.Count });
        }
    }
}
