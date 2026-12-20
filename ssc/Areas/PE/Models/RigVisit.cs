using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ssc.Areas.PE.Models
{
    public class RigVisit
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string _id { get; set; }
        public string well { get; set; }
        public DateTime? install_date { get; set; }
        public DateTime? off_date { get; set; }
        public string lifting { get; set; }
        public string type { get; set; }
        public string downhole { get; set; }
        public bool IsRodRotator { get; set; }
        public decimal? pumping_size { get; set; }
        public decimal? cap { get; set; }
        public decimal? off_days { get; set; }
        public decimal? lifetime { get; set; }
        public decimal? fig_curr_gross { get; set; }
        public decimal? fig_curr_net { get; set; }
        public decimal? wc { get; set; }
        public decimal? pump_eff { get; set; }
        public decimal? intake { get; set; }
        public decimal? subm { get; set; }
        public string remarks { get; set; }
        public string rig_report { get; set; }
        public decimal? sr_tigaperempat { get; set; }
        public decimal? sr_tujuhperlapan { get; set; }
        public decimal? sr_satu { get; set; }
        public decimal? pprl { get; set; }
        public decimal? mprl { get; set; }
        public decimal? mprl_per_prl { get; set; }
        public decimal? pip { get; set; }
        public decimal? calc_pd { get; set; }
        public decimal? fillage { get; set; }
        public decimal? spm { get; set; }
        public decimal? sl { get; set; }
        public string rod_failure { get; set; }
        public decimal? at_tiga { get; set; }
        public decimal? at_tujuh { get; set; }
        public decimal? at_satu { get; set; }
        public string created_by { get; set; }
        public DateTime? created_date { get; set; }
        public string updated_by { get; set; }
        public DateTime? updated_date { get; set; }
        public RigVisitError _error { get; set; }
    }

    public class RigVisitError
    {
        public ErrorItem _row { get; set; }
        public ErrorItem well { get; set; }
        public ErrorItem install_date { get; set; }
        public ErrorItem off_date { get; set; }
        public ErrorItem lifting { get; set; }
        public ErrorItem type { get; set; }
        public ErrorItem downhole { get; set; }
        public ErrorItem IsRodRotator { get; set; }
        public ErrorItem pumping_size { get; set; }
        public ErrorItem cap { get; set; }
        public ErrorItem off_days { get; set; }
        public ErrorItem lifetime { get; set; }
        public ErrorItem fig_curr_gross { get; set; }
        public ErrorItem fig_curr_net { get; set; }
        public ErrorItem wc { get; set; }
        public ErrorItem pump_eff { get; set; }
        public ErrorItem intake { get; set; }
        public ErrorItem subm { get; set; }
        public ErrorItem remarks { get; set; }
        public ErrorItem rig_report { get; set; }
        public ErrorItem sr_tigaperempat { get; set; }
        public ErrorItem sr_tujuhperlapan { get; set; }
        public ErrorItem sr_satu { get; set; }
        public ErrorItem pprl { get; set; }
        public ErrorItem mprl { get; set; }
        public ErrorItem mprl_per_prl { get; set; }
        public ErrorItem pip { get; set; }
        public ErrorItem calc_pd { get; set; }
        public ErrorItem fillage { get; set; }
        public ErrorItem spm { get; set; }
        public ErrorItem sl { get; set; }
        public ErrorItem rod_failure { get; set; }
        public ErrorItem at_tiga { get; set; }
        public ErrorItem at_tujuh { get; set; }
        public ErrorItem at_satu { get; set; }
    }

    public class RigVisitList
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public Object[] _id { get; set; }
        public Object[] well { get; set; }
        public Object[] install_date { get; set; }
        public Object[] off_date { get; set; }
        public Object[] lifting { get; set; }
        public Object[] type { get; set; }
        public Object[] downhole { get; set; }
        public Object[] IsRodRotator { get; set; }
        public Object[] pumping_size { get; set; }
        public Object[] cap { get; set; }
        public Object[] off_days { get; set; }
        public Object[] lifetime { get; set; }
        public Object[] fig_curr_gross { get; set; }
        public Object[] fig_curr_net { get; set; }
        public Object[] wc { get; set; }
        public Object[] pump_eff { get; set; }
        public Object[] intake { get; set; }
        public Object[] subm { get; set; }
        public Object[] remarks { get; set; }
        public Object[] rig_report { get; set; }
        public Object[] sr_tigaperempat { get; set; }
        public Object[] sr_tujuhperlapan { get; set; }
        public Object[] sr_satu { get; set; }
        public Object[] pprl { get; set; }
        public Object[] mprl { get; set; }
        public Object[] mprl_per_prl { get; set; }
        public Object[] pip { get; set; }
        public Object[] calc_pd { get; set; }
        public Object[] fillage { get; set; }
        public Object[] spm { get; set; }
        public Object[] sl { get; set; }
        public Object[] rod_failure { get; set; }
        public Object[] at_tiga { get; set; }
        public Object[] at_tujuh { get; set; }
        public Object[] at_satu { get; set; }
    }

    public class RigVisitTmp
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string _id { get; set; }
        public int error_count { get; set; }
        public RigVisit[] items { get; set; }
    }
}
