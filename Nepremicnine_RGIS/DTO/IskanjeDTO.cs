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
}
