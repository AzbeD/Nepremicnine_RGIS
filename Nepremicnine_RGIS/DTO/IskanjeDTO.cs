using System.ComponentModel.DataAnnotations;

public class IskanjeDTO
{
    [StringLength(200)] public string? Lokacija { get; set; }
    [Range(0, 9999999999)] public decimal? MinCena { get; set; }
    [Range(0, 9999999999)] public decimal? MaxCena { get; set; }
    [Range(0, 9999999999)] public double? MinKvadratura { get; set; }
    [Range(0, 9999999999)] public double? MaxKvadratura { get; set; }
    [Range(0, 9999999999)] public int? SteviloSob { get; set; }
    [EnumDataType(typeof(TipNepremicnine))] public TipNepremicnine? Tip { get; set; }
    public string? RazvrstiPo { get; set; }
    public string? Smer { get; set; }
}

public class ShranjenoIskanjeDTO
{
    public int Id { get; set; }
    public string? Lokacija { get; set; }
    public decimal? MinCena { get; set; }
    public decimal? MaxCena { get; set; }
    public double? MinKvadratura { get; set; }
    public double? MaxKvadratura { get; set; }
    public int? SteviloSob { get; set; }
    public TipNepremicnine? Tip { get; set; }
    public DateTime DatumShranjevanja { get; set; }
}