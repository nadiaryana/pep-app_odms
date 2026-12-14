using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Web.Http;
using MongoDB.Driver;
using MongoDB.Bson;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using ssc.Areas.PE.Models;
using System.Globalization;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.IO;
using System.Text.RegularExpressions;

namespace ssc.Areas.PE.Controllers
{
    [Route("api/pe/laporan")]
    [ApiController]
    public class LaporanLabController : ControllerBase
    {
        private IMongoDatabase database;
        private readonly IMongoCollection<LaporanLab> _laporan;
        private readonly IMongoCollection<LaporanLabTmp> _laporan_tmp;
        private ProjectionDefinition<LaporanLab> _fields;

        public LaporanLabController(IPEDatabaseSettings settings)
        {
            var client = new MongoClient(settings.ConnectionString);
            database = client.GetDatabase("pe");

            _laporan = database.GetCollection<LaporanLab>("laporan");
            _laporan_tmp = database.GetCollection<LaporanLabTmp>("laporan_tmp");
            _fields = Builders<LaporanLab>.Projection
                .Include(t => t.nomor)
                .Include(t => t.date)
                .Include(t => t.well)
                .Include(t => t.sed)
                .Include(t => t.water)
                .Include(t => t.sludge)
                .Include(t => t.total)
                .Include(t => t.api)
                .Include(t => t.sg)
                .Include(t => t.density_obs)
                .Include(t => t.density_dua)
                .Include(t => t.pp)
                .Include(t => t.temperature)
                .Include(t => t.visc)
                .Include(t => t.cl)
                .Include(t => t.rw)
                .Include(t => t.keterangan);
        }

        [Authorize("PeLaporanLab Read")]
        [HttpGet]
        public ActionResult Get(String sort = "date", String order = "desc", int page = 0, int pagesize = 50, String filter = "", String columnfilter = "", string mode = "")
        {

            //var _items = _tickets.Find(t => true);
            FilterDefinition<LaporanLab> xfilter = Builders<LaporanLab>.Filter.Ne("a", "b");
            FilterDefinition<LaporanLab> xcolfilter;

            if (!String.IsNullOrWhiteSpace(filter))
            {
                filter = filter.ToLower();
                xfilter =
                    Builders<LaporanLab>.Filter.Regex(t => t.nomor, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.date, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.well, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.sed, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.water, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.sludge, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.total, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.api, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.sg, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.density_obs, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.density_dua, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.pp, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.temperature, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.visc, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.cl, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.rw, new BsonRegularExpression(filter, "i")) |
                    Builders<LaporanLab>.Filter.Regex(t => t.keterangan, new BsonRegularExpression(filter, "i"));
            }

            if (!String.IsNullOrWhiteSpace(columnfilter))
            {
                xcolfilter = Builders<LaporanLab>.Filter.Ne("a", "b");
                LaporanLabList colfilter = JsonConvert.DeserializeObject<LaporanLabList>(columnfilter);
                ApplyDecimalFilter(ref xcolfilter, colfilter.nomor, "nomor", t => t.nomor);
                if (colfilter.date?.ToList().Count(c => !(c is JObject)) > 0) { var tzOffset = TimeZoneInfo.Local.BaseUtcOffset.ToString(@"hh\:mm"); xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.date.ToList().Select(c => (c is DateTime) ? Builders<LaporanLab>.Filter.Eq(t => t.date, new BsonDateTime(((DateTime)c).ToUniversalTime())) : "{$expr:{$regexMatch:{input:{$dateToString:{format:\"%d %m %Y\",date:\"$date\",timezone:\"+0" + tzOffset + "\"}},regex:/" + ReplaceMonth((string)c) + "/i}}}")); }

                // if (colfilter.date?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.date.ToList().Select(c => (c is DateTime) ? Builders<LaporanLab>.Filter.Eq(t => t.date, new BsonDateTime((DateTime)c)) : "{$expr:{$regexMatch:{input:{$dateToString:{format:\"%d %m %Y\",date:\"$date\",timezone:\"" + TimeZoneInfo.Local.DisplayName.Substring(4, 6) + "\"}},regex:/" + ReplaceMonth((string)c) + "/i}}}"));
                if (colfilter.well?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.well.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.well, new BsonRegularExpression((string)c, "i"))));
                ApplyDecimalFilter(ref xcolfilter, colfilter.sed, "sed", t => t.sed);
                ApplyDecimalFilter(ref xcolfilter, colfilter.water, "water", t => t.water);
                ApplyDecimalFilter(ref xcolfilter, colfilter.sludge, "sludge", t => t.sludge);
                ApplyDecimalFilter(ref xcolfilter, colfilter.total, "total", t => t.total);
                if (colfilter.api?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.api.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.api, new BsonRegularExpression((string)c, "i"))));
                ApplyDecimalFilter(ref xcolfilter, colfilter.sg, "sg", t => t.sg);
                ApplyDecimalFilter(ref xcolfilter, colfilter.density_obs, "density_obs", t => t.density_obs);
                // if (colfilter.density_dua?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.density_dua.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Eq(t => t.density_dua, Convert.ToDecimal(c))));
                if (colfilter.density_dua?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.density_dua.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.density_dua, new BsonRegularExpression((string)c, "i"))));
                if (colfilter.pp?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.pp.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.pp, new BsonRegularExpression((string)c, "i"))));
                if (colfilter.temperature?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.temperature.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.temperature, new BsonRegularExpression((string)c, "i"))));
                // if (colfilter.temperature?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.temperature.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Eq(t => t.temperature, Convert.ToDecimal(c))));
                ApplyDecimalFilter(ref xcolfilter, colfilter.visc, "visc", t => t.visc);
                if (colfilter.cl?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.cl.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.cl, new BsonRegularExpression((string)c, "i"))));
                // if (colfilter.rw?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.rw.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Eq(t => t.rw, Convert.ToDecimal(c))));
                if (colfilter.rw?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.rw.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.rw, new BsonRegularExpression((string)c, "i"))));
                if (colfilter.keterangan?.ToList().Count(c => !(c is JObject)) > 0) xcolfilter = xcolfilter & Builders<LaporanLab>.Filter.Or(colfilter.keterangan.ToList().Where(c => !(c is JObject)).Select(c => Builders<LaporanLab>.Filter.Regex(t => t.keterangan, new BsonRegularExpression((string)c, "i"))));


                foreach (string log in DailyCommon._logical)
                {
                    if (colfilter.nomor?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.nomor.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$nomor\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.date?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.date.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[\"$date\",ISODate(\"{1}\")]}}", ((JObject)c).GetValue("opr"), DateTime.Parse(((JObject)c).GetValue("val").ToString()).ToString("yyyy-MM-ddTHH:mm:ssZ"))).ToArray()), log);
                    if (colfilter.well?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.well.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{$regexMatch:{{input:\"$well\",regex:\"{0}\",options:\"i\"}}}}", DailyCommon.TextPattern(((JObject)c).GetValue("opr").ToString(), ((JObject)c).GetValue("val").ToString()))).ToArray()), log);
                    if (colfilter.sed?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.sed.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$sed\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.water?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.water.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$water\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.sludge?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.sludge.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$sludge\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.total?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.total.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$total\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.api?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.api.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{$regexMatch:{{input:\"$api\",regex:\"{0}\",options:\"i\"}}}}", DailyCommon.TextPattern(((JObject)c).GetValue("opr").ToString(), ((JObject)c).GetValue("val").ToString()))).ToArray()), log);
                    if (colfilter.sg?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.sg.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$sg\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.density_obs?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.density_obs.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$density_obs\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.density_dua?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.density_dua.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$density_dua\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.pp?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.pp.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{$regexMatch:{{input:\"$pp\",regex:\"{0}\",options:\"i\"}}}}", DailyCommon.TextPattern(((JObject)c).GetValue("opr").ToString(), ((JObject)c).GetValue("val").ToString()))).ToArray()), log);
                    if (colfilter.temperature?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.temperature.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$temperature\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.visc?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.visc.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$visc\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.cl?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.cl.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{$regexMatch:{{input:\"$cl\",regex:\"{0}\",options:\"i\"}}}}", DailyCommon.TextPattern(((JObject)c).GetValue("opr").ToString(), ((JObject)c).GetValue("val").ToString()))).ToArray()), log);
                    if (colfilter.rw?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.rw.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{${0}:[{{$toDecimal:\"$rw\"}},{1}]}}", ((JObject)c).GetValue("opr"), ((JObject)c).GetValue("val"))).ToArray()), log);
                    if (colfilter.keterangan?.ToList().Count(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log) > 0) { xcolfilter = xcolfilter & String.Format("{{$expr:{{$and:[{{${1}:[{0}]}}]}}}}", String.Join(",", colfilter.keterangan.ToList().Where(c => (c is JObject) && ((JObject)c).GetValue("log").ToString() == log).Select(c => String.Format("{{$regexMatch:{{input:\"$keterangan\",regex:\"{0}\",options:\"i\"}}}}", DailyCommon.TextPattern(((JObject)c).GetValue("opr").ToString(), ((JObject)c).GetValue("val").ToString()))).ToArray()), log); }

                }

                xfilter = xfilter & xcolfilter;
            }

            var _items = _laporan.Find(xfilter, new FindOptions() { Collation = new Collation("en_US", numericOrdering: true) });
            var total_count = _items.CountDocuments();

            switch (sort)
            {
                case "nomor": _items = (order == "asc") ? _items.SortBy(t => t.nomor) : _items.SortByDescending(t => t.nomor); break;
                case "date": _items = (order == "asc") ? _items.SortBy(t => t.date) : _items.SortByDescending(t => t.date); break;
                case "well": _items = (order == "asc") ? _items.SortBy(t => t.well) : _items.SortByDescending(t => t.well); break;
                case "sed": _items = (order == "asc") ? _items.SortBy(t => t.sed) : _items.SortByDescending(t => t.sed); break;
                case "water": _items = (order == "asc") ? _items.SortBy(t => t.water) : _items.SortByDescending(t => t.water); break;
                // case "cdfl": _items = (order == "asc") ? _items.SortBy(t => t.cdfl) : _items.SortByDescending(t => t.cdfl); break;
                case "sludge": _items = (order == "asc") ? _items.SortBy(t => t.sludge) : _items.SortByDescending(t => t.sludge); break;
                case "total": _items = (order == "asc") ? _items.SortBy(t => t.total) : _items.SortByDescending(t => t.total); break;
                case "api": _items = (order == "asc") ? _items.SortBy(t => t.api) : _items.SortByDescending(t => t.api); break;
                case "sg": _items = (order == "asc") ? _items.SortBy(t => t.sg) : _items.SortByDescending(t => t.sg); break;
                case "density_obs": _items = (order == "asc") ? _items.SortBy(t => t.density_obs) : _items.SortByDescending(t => t.density_obs); break;
                case "density_dua": _items = (order == "asc") ? _items.SortBy(t => t.density_dua) : _items.SortByDescending(t => t.density_dua); break;
                case "pp": _items = (order == "asc") ? _items.SortBy(t => t.pp) : _items.SortByDescending(t => t.pp); break;
                case "temperature": _items = (order == "asc") ? _items.SortBy(t => t.temperature) : _items.SortByDescending(t => t.temperature); break;
                case "visc": _items = (order == "asc") ? _items.SortBy(t => t.visc) : _items.SortByDescending(t => t.visc); break;
                case "cl": _items = (order == "asc") ? _items.SortBy(t => t.cl) : _items.SortByDescending(t => t.cl); break;
                case "rw": _items = (order == "asc") ? _items.SortBy(t => t.rw) : _items.SortByDescending(t => t.rw); break;
                case "keterangan": _items = (order == "asc") ? _items.SortBy(t => t.keterangan) : _items.SortByDescending(t => t.keterangan); break;
            }

            switch (mode)
            {
                case "":
                case null:
                    List<LaporanLab> items = _items
                    .Skip(page * pagesize)
                    .Limit(pagesize)
                    .Project<LaporanLab>(_fields).ToList();

                    return new JsonResult(new
                    {
                        total_count = total_count,
                        incomplete_result = false,
                        items = items,
                    })
                    {
                        StatusCode = StatusCodes.Status200OK
                    };

                case "excel":
                    return GetExcel(_items
                    //.Limit(10000)
                    .Project<LaporanLab>(_fields).ToList());

                default:
                    dynamic res;
                    switch (mode)
                    {
                        // Kolom teks: jangan di-deserialize sebagai decimal
                        // (nilainya bisa berisi "K.A : 65%", dsb.).
                        case "well":
                        case "api":
                        case "density_dua":
                        case "pp":
                        case "temperature":
                        case "cl":
                        case "rw":
                        case "keterangan":
                            res = _laporan.Distinct<string>(mode, xfilter)
                                .ToEnumerable()
                                .Where(t => t != null)
                                .OrderBy(t => t)
                                .ToList();
                            break;
                        case "date":
                            res = _laporan.Distinct<DateTime?>(mode, xfilter).ToEnumerable().OrderByDescending(t => t).ToList();
                            break;
                        default:
                            try
                            {
                                res = _laporan.Distinct<decimal?>(mode, xfilter).ToEnumerable().OrderBy(t => t).ToList();
                            }
                            catch (FormatException)
                            {
                                // Sebagian data lama bisa berisi teks; fallback ke string.
                                res = _laporan.Distinct<string>(mode, xfilter)
                                    .ToEnumerable()
                                    .Where(t => t != null)
                                    .OrderBy(t => t)
                                    .ToList();
                            }
                            break;
                    }

                    return new JsonResult(new
                    {
                        //total_count = res.Count(),
                        items = res,
                    });
            }

        }

        private string ReplaceMonth(string str)
        {
            str = str.ToLower();
            for (var m = 1; m <= 12; m++)
            {
                string monthName = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(m).ToLower();
                if (str.IndexOf(monthName) != -1 && str.Trim() != monthName)
                {
                    str = str.Replace(monthName, m.ToString().PadLeft(2, '0'));
                    break;
                }
            }
            return str;
        }

        public ActionResult GetExcel(List<LaporanLab> items)
        {
            var workbook = new ExcelPackage();
            var ws = workbook.Workbook.Worksheets.Add("LaporanLab");
            ws.Cells[1, 1].Value = "Nomor";
            ws.Cells[1, 1, 2, 1].Merge = true;
            ws.Cells[1, 2].Value = "Date";
            ws.Cells[1, 2, 2, 2].Merge = true;
            ws.Cells[1, 3].Value = " Well";
            ws.Cells[1, 3, 2, 3].Merge = true;

            ws.Cells[1, 4].Value = "BS&W";
            ws.Cells[1, 4, 1, 7].Merge = true;
            ws.Cells[2, 4].Value = "SED%"; ;
            ws.Cells[2, 5].Value = "WATER%";
            ws.Cells[2, 6].Value = "SLUDGE%";
            ws.Cells[2, 7].Value = "TOTAL%";

            ws.Cells[1, 8].Value = "Pemeriksaan Laboratorium%";
            ws.Cells[1, 8, 1, 17].Merge = true;
            ws.Cells[2, 8].Value = "API 60°F";
            ws.Cells[2, 9].Value = "SG 60°F";
            ws.Cells[2, 10].Value = "DENSITY OBS'D";
            ws.Cells[2, 11].Value = "DENSITY 15°C";
            ws.Cells[2, 12].Value = "PP °F";
            ws.Cells[2, 13].Value = "TEMP °C";
            ws.Cells[2, 14].Value = "VISC, cP";
            ws.Cells[2, 15].Value = "CL-";
            ws.Cells[2, 16].Value = "RW °F/Ω";
            ws.Cells[2, 17].Value = "Keterangan";

            ws.Cells[1, 1, 1, 17].Style.Font.Bold = true;
            ws.Cells[1, 1, 3, 17].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
            ws.Cells[1, 1, 3, 17].Style.VerticalAlignment = ExcelVerticalAlignment.Top;

            for (int c = 1; c <= 17; c++)
            {
                //ws.Column(c).AutoFit();
            }

            for (int i = 0; i < items.Count(); i++)
            {
                var t = items.ElementAt(i);

                ws.Cells[3 + i, 1].Value = t.nomor;
                ws.Cells[3 + i, 2].Style.Numberformat.Format = "d-MMM-yy";
                ws.Cells[3 + i, 2].Value = t.date.HasValue ? t.date.Value.ToLocalTime().ToOADate() : (double?)null;
                ws.Cells[3 + i, 3].Value = t.well;
                ws.Cells[3 + i, 4].Value = t.sed;
                ws.Cells[3 + i, 5].Value = t.water;
                ws.Cells[3 + i, 6].Value = t.sludge;
                ws.Cells[3 + i, 7].Value = t.total;
                ws.Cells[3 + i, 8].Value = t.api;
                ws.Cells[3 + i, 9].Value = t.sg;
                ws.Cells[3 + i, 10].Value = t.density_obs;
                ws.Cells[3 + i, 11].Value = t.density_dua;
                ws.Cells[3 + i, 12].Value = t.pp;
                ws.Cells[3 + i, 13].Value = t.temperature;
                ws.Cells[3 + i, 14].Value = t.visc;
                ws.Cells[3 + i, 15].Value = t.cl;
                ws.Cells[3 + i, 16].Value = t.rw;
                ws.Cells[3 + i, 17].Value = t.keterangan;
            }

            MemoryStream memoryStream = new MemoryStream(workbook.GetAsByteArray());
            memoryStream.Position = 0;
            return File(memoryStream, "application/vnd.ms-excel", "LaporanLab.xlsx");
        }

        [Authorize("PeLaporanLab Add")]
        [HttpPost("UploadFiles")]
        public async Task<IActionResult> Post(List<IFormFile> files)
        {
            long size = files.Sum(f => f.Length);

            // full path to file in temp location
            var filePath = Path.GetTempFileName();

            foreach (var formFile in files)
            {
                if (formFile.Length > 0)
                {
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await formFile.CopyToAsync(stream);
                    }
                }
            }

            var fi = new FileInfo(filePath);

            var workbook = new ExcelPackage(fi);
            var ws = workbook.Workbook.Worksheets.First();
            int rowCount = ws.Dimension.End.Row;

            List<LaporanLab> items = new List<LaporanLab>();
            int error_count = 0;

            for (var r = 3; r <= rowCount; r++)
            {
                if (!string.IsNullOrWhiteSpace(ws.Cells[r, 1].Value?.ToString()))
                {
                    LaporanLab _row = new LaporanLab();
                    LaporanLabError _row_error = new LaporanLabError();
                    int last_error_count = error_count;

                    if (!String.IsNullOrWhiteSpace(ws.Cells[r, 2].Value?.ToString()))
                    {
                        try
                        {
                            if (ws.Cells[r, 2].Value.GetType() == DateTime.Now.GetType())
                            {
                                _row.date = (DateTime?)ws.Cells[r, 2].Value;
                            }
                            else
                            {
                                _row.date = DateTime.FromOADate(double.Parse(ws.Cells[r, 2].Value?.ToString().Trim()));
                            }
                        }
                        catch (Exception e)
                        {
                            _row_error.date = new ErrorItem { value = ws.Cells[r, 2].Value?.ToString(), message = e.Message };
                            error_count++;
                        }
                    }
                    else
                    {
                        _row_error.date = new ErrorItem { value = "(Blank)", message = "Blank date is not allowed" };
                        error_count++;
                    }

                    var stringMappings = new[]
                    {
                        // new { key = "nomor", col = 1, required = true, errorMsg = "ID wajib diisi"},
                        new { key = "well", col = 3, required = true, errorMsg = "" },
                        new { key = "api", col = 8, required = false, errorMsg = "" },
                        new { key = "keterangan", col = 17, required = false, errorMsg = "" },
                        new { key = "pp", col = 12, required = false, errorMsg = "" },
                        new { key = "density_dua", col = 11, required = false, errorMsg = "" },
                        new { key = "temperature", col = 13, required = false, errorMsg = "" },
                        new { key = "cl", col = 15, required = false, errorMsg = "" },
                        new { key = "rw", col = 16, required = false, errorMsg = "" },

                    };

                    foreach (var mapping in stringMappings)
                    {
                        var rawValue = ws.Cells[r, mapping.col].Value;
                        var strValue = rawValue?.ToString().Trim();

                        var prop = typeof(LaporanLab).GetProperty(mapping.key);
                        var errorProp = typeof(LaporanLabError).GetProperty(mapping.key);

                        if (!string.IsNullOrWhiteSpace(strValue))
                        {
                            prop?.SetValue(_row, strValue);
                        }
                        else
                        {
                            if (mapping.required)
                            {
                                errorProp?.SetValue(_row_error, new ErrorItem { value = "(Blank)", message = mapping.errorMsg });
                                error_count++;
                            }
                            prop?.SetValue(_row, null);
                        }
                    }

                    // decimal mappings
                    // Column indexes based on the provided Excel structure
                    var mappings = new[]
                    {

                        new { key = "nomor", col = 1 },
                        new { key = "sed", col = 4 },
                        new { key = "water", col = 5 },
                        new { key = "sludge", col = 6 },
                        new { key = "total", col = 7 },
                        new { key = "sg", col = 9 },
                        new { key = "density_obs", col = 10 },
                        new { key = "visc", col = 14 },

                    };

                    foreach (var mapping in mappings)
                    {
                        var rawValue = ws.Cells[r, mapping.col].Value;

                        // If empty → null
                        if (rawValue == null || string.IsNullOrWhiteSpace(rawValue.ToString()))
                        {
                            typeof(LaporanLab).GetProperty(mapping.key)?.SetValue(_row, null);
                            continue;
                        }

                        string strValue = rawValue.ToString().Trim();
                        // if value equal '-' → null
                        if (strValue == "-")
                        {
                            typeof(LaporanLab).GetProperty(mapping.key)?.SetValue(_row, null);
                            continue;
                        }

                        decimal num;
                        bool parsed = false;

                        // Excel stores most numbers as double
                        if (rawValue is double dbl)
                        {
                            num = Convert.ToDecimal(dbl);
                            parsed = true;
                        }
                        else if (rawValue is int itg)
                        {
                            num = Convert.ToDecimal(itg);
                            parsed = true;
                        }
                        else
                        {
                            // Last fallback: parse string
                            parsed = decimal.TryParse(strValue, out num);
                        }

                        if (parsed)
                        {
                            typeof(LaporanLab).GetProperty(mapping.key)?.SetValue(_row, num);
                        }
                        else
                        {
                            typeof(LaporanLab).GetProperty(mapping.key)?.SetValue(_row, null);

                            typeof(LaporanLabError).GetProperty(mapping.key)?.SetValue(
                                _row_error,
                                new ErrorItem
                                {
                                    value = strValue,
                                    message = "Invalid number"
                                }
                            );

                            error_count++;
                        }
                    }


                    if (error_count > last_error_count)
                    {
                        _row_error._row = new ErrorItem { value = "error", message = "Error found" };
                    }

                    _row._error = _row_error;

                    items.Add(_row);
                }
            }

            LaporanLabTmp _tmp = new LaporanLabTmp
            {
                error_count = error_count,
                items = items.ToArray()
            };
            _laporan_tmp.InsertOne(_tmp);

            return Ok(new
            {
                _id = _tmp._id,
                //items = items,
                error_count = error_count
            });
        }

        [Authorize("PeLaporanLab Add")]
        [HttpGet("Tmp")]
        public ActionResult GetTmp(string _id, String sort = "date", String order = "desc", int page = 0, int pagesize = 50, String filter = "", String columnfilter = "", string mode = "")
        {
            LaporanLabTmp _tmp = _laporan_tmp.Find(t => t._id == _id).FirstOrDefault();
            List<LaporanLab> _tmpitems = _tmp.items.ToList();
            if (mode == "error")
            {
                _tmpitems = _tmpitems.Where(r => r._error._row?.value == "error").ToList();
            }
            else if (mode == "warning")
            {
                _tmpitems = _tmpitems.Where(r => r._error._row?.value == "warning").ToList();
            }
            else
            {
                _tmpitems = _tmpitems
                .OrderByDescending(r => r._error._row?.value == "error") // error paling atas
                .ThenByDescending(r => r._error._row?.value == "warning") // lanjut warning
                .ThenByDescending(r => r.date) // lalu normal pakai date
                .ToList();
            }
            int total_count = _tmpitems.Count();
            if (pagesize * (page + 1) > total_count) pagesize = total_count - (page * pagesize);

            if (_tmp != null)
            {
                List<LaporanLab> items = _tmpitems.ToList().GetRange(page * pagesize, pagesize);
                return new JsonResult(new
                {
                    total_count = total_count,
                    error_count = _tmp.error_count,
                    incomplete_result = false,
                    items = items,
                })
                {
                    StatusCode = StatusCodes.Status200OK
                };
            }
            else
            {
                return BadRequest();
            }


        }

        [Authorize("PeLaporanLab Add")]
        [HttpGet("SaveData")]
        public async Task<ActionResult> SaveData(string _id)
        {
            try
            {
                LaporanLabTmp _tmp = _laporan_tmp.Find(t => t._id == _id).FirstOrDefault();

                if (_tmp == null || _tmp.error_count > 0)
                {
                    throw new Exception();
                }

                List<LaporanLab> items = _tmp.items.ToList();

                DateTime? min_date = items.Select(m => m.date).Min();
                string[] wells = items.Select(m => m.well).ToArray();

                long created_count = 0;
                long modified_count = 0;

                foreach (LaporanLab item in items)
                {
                    item._error = null;

                    var filter = Builders<LaporanLab>.Filter.And(
                        Builders<LaporanLab>.Filter.Eq(t => t.nomor, item.nomor),
                        Builders<LaporanLab>.Filter.Eq(t => t.date, item.date),
                        Builders<LaporanLab>.Filter.Eq(t => t.well, item.well),
                        Builders<LaporanLab>.Filter.Eq(t => t.sed, item.sed),
                        Builders<LaporanLab>.Filter.Eq(t => t.water, item.water),
                        Builders<LaporanLab>.Filter.Eq(t => t.sludge, item.sludge),
                        Builders<LaporanLab>.Filter.Eq(t => t.total, item.total),
                        Builders<LaporanLab>.Filter.Eq(t => t.api, item.api),
                        Builders<LaporanLab>.Filter.Eq(t => t.sg, item.sg),
                        Builders<LaporanLab>.Filter.Eq(t => t.density_obs, item.density_obs),
                        Builders<LaporanLab>.Filter.Eq(t => t.density_dua, item.density_dua),
                        Builders<LaporanLab>.Filter.Eq(t => t.pp, item.pp),
                        Builders<LaporanLab>.Filter.Eq(t => t.temperature, item.temperature),
                        Builders<LaporanLab>.Filter.Eq(t => t.visc, item.visc),
                        Builders<LaporanLab>.Filter.Eq(t => t.cl, item.cl),
                        Builders<LaporanLab>.Filter.Eq(t => t.rw, item.rw),
                        Builders<LaporanLab>.Filter.Eq(t => t.keterangan, item.keterangan)
                    );

                    var update = Builders<LaporanLab>.Update
                        .Set(t => t.updated_by, User.Identity.Name)
                        .Set(t => t.updated_date, DateTime.Now)
                        .SetOnInsert(t => t.created_by, User.Identity.Name)
                        .SetOnInsert(t => t.created_date, DateTime.Now);

                    var result = await _laporan.UpdateOneAsync(
                        filter,
                        update,
                        new UpdateOptions() { IsUpsert = true }
                    );

                    modified_count += result.ModifiedCount;
                    created_count += result.ModifiedCount;
                }
                _laporan_tmp.DeleteOne(d => d._id == _id);

                // long modified_count = DailyCommon.RecalculateFields(min_date, wells, User.Identity.Name);

                return Ok(new
                {
                    modified_count = modified_count,
                    created_count = created_count,
                    total_count = items.Count()
                });
            }
            catch (Exception e)
            {
                return BadRequest();
            }
        }

        [Authorize("PeLaporanLab Read")]
        [HttpGet("GetChart")]
        public ActionResult GetChart([FromQuery] DateTime? start_date, [FromQuery] DateTime? end_date, [FromQuery] string[] well)
        {
            try
            {
                if (!start_date.HasValue || !end_date.HasValue || well == null || well.Length == 0)
                {
                    return BadRequest(new { message = "start_date, end_date, and well parameters are required" });
                }

                // Get laporan data
                var laporan_data = _laporan.Find(
                    r => well.Contains(r.well) &&
                    r.date >= start_date && r.date <= end_date
                ).Project<LaporanLab>(_fields).ToList()
                    .OrderBy(t => t.date)
                    .ThenBy(t => t.well)
                    .Select(s => new
                    {
                        date = s.date.HasValue ? TimeZoneInfo.ConvertTimeFromUtc(s.date.Value, TimeZoneInfo.Local) : (DateTime?)null,
                        well = s.well,
                        water = s.water,
                        sed = s.sed,
                        sludge = s.sludge,
                        total = s.total,
                        api = s.api,
                        sg = s.sg,
                        density_obs = s.density_obs,
                        density_dua = s.density_dua,
                        pp = s.pp,
                        temperature = s.temperature,
                        visc = s.visc,
                        cl = s.cl,
                        rw = s.rw,
                        keterangan = s.keterangan
                    });

                return Ok(new { data = laporan_data });
            }
            catch (Exception e)
            {
                return BadRequest(new { message = "Error retrieving chart data", error = e.Message });
            }
        }

        [Authorize("PeLaporanLab Delete")]
        [HttpDelete]
        public ActionResult Delete([Microsoft.AspNetCore.Mvc.FromBody] string[] _ids)
        {
            try
            {
                var id_values = BulkDelete.ToIdValues(_ids);
                if (id_values.Count == 0)
                {
                    return Ok(new { deleted_count = 0, total_count = 0 });
                }

                DeleteResult res = _laporan.DeleteMany(Builders<LaporanLab>.Filter.In("_id", id_values));
                return Ok(new
                {
                    deleted_count = res.DeletedCount,
                    total_count = id_values.Count
                });
            }
            catch (MongoException e)
            {
                return BadRequest();
            }
        }

        /// <summary>
        /// Filter kolom numerik yang aman: nilai yang tidak bisa di-parse sebagai angka
        /// tidak lagi melempar FormatException, melainkan diperlakukan sebagai
        /// pencarian teks (contains) pada kolom tersebut.
        /// </summary>
        private static void ApplyDecimalFilter(
            ref FilterDefinition<LaporanLab> filter,
            Object[] values,
            string fieldName,
            System.Linq.Expressions.Expression<Func<LaporanLab, decimal?>> field)
        {
            if (values == null)
                return;

            var numbers = new List<decimal>();
            var patterns = new List<string>();

            foreach (var value in values)
            {
                if (value is JObject)
                    continue;

                var text = ToFilterText(value);
                if (String.IsNullOrEmpty(text))
                    continue;

                decimal number;
                if (decimal.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out number))
                    numbers.Add(number);
                else
                    patterns.Add(text);
            }

            if (numbers.Count > 0)
            {
                filter = filter & Builders<LaporanLab>.Filter.Or(
                    numbers.Select(v => Builders<LaporanLab>.Filter.Eq(field, v)));
            }

            if (patterns.Count > 0)
            {
                filter = filter & Builders<LaporanLab>.Filter.Or(
                    patterns.Select(p => (FilterDefinition<LaporanLab>)(
                        "{$expr:{$regexMatch:{input:{$toString:\"$" + fieldName + "\"},regex:\"" + Regex.Escape(p) + "\",options:\"i\"}}}")));
            }
        }

        private static string ToFilterText(object value)
        {
            var text = value == null ? null : value.ToString().Trim();

            if (!String.IsNullOrEmpty(text) && text.Length > 1 && text.StartsWith("^") && text.EndsWith("$"))
                text = text.Substring(1, text.Length - 2);

            return text;
        }
    }
}