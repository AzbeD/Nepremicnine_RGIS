public class ZgodovinaIskanjaDTO // objekt ko vrnemo prek api
{
    public int Id { get; set; }
    public string? Lokacija { get; set; }
    public decimal? MinCena { get; set; }
    public decimal? MaxCena { get; set; }
    public double? MinKvadratura { get; set; }
    public double? MaxKvadratura { get; set; }
    public int? SteviloSob { get; set; }
    public TipNepremicnine? Tip { get; set; }
    public DateTime DatumIskanja { get; set; }
}