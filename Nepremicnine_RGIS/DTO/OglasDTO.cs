using System.ComponentModel.DataAnnotations;

public class UstvariOglasDTO
{
    [Required, StringLength(150, MinimumLength = 5)] public string Naslov { get; set; } = "";
    [Required, StringLength(5000)] public string Opis { get; set; } = "";
    [Range(0.01, 100_000_000)] public decimal Cena { get; set; }
    [Required, StringLength(200)] public string Lokacija { get; set; } = "";
    [Range(1, 100_000)] public double Kvadratura { get; set; }
    [Range(0, 100)] public int SteviloSob { get; set; }
    [EnumDataType(typeof(TipNepremicnine))] public TipNepremicnine Tip { get; set; }
    public DateTime? DatumVselitve { get; set; }
}

public class UrediOglasDTO
{
    [StringLength(150, MinimumLength = 5)] public string? Naslov { get; set; }
    [StringLength(5000)] public string? Opis { get; set; }
    [Range(0.01, 100_000_000)] public decimal? Cena { get; set; }
    [StringLength(200)] public string? Lokacija { get; set; }
    [Range(1, 100_000)] public double? Kvadratura { get; set; }
    [Range(0, 100)] public int? SteviloSob { get; set; }
    [EnumDataType(typeof(TipNepremicnine))] public TipNepremicnine? Tip { get; set; }
    public DateTime? DatumVselitve { get; set; }
}

public class OddanoDTO
{
    public bool JeOddano { get; set; } = true;
}

public class OglasDTO
{
    public int Id { get; set; }
    public int ProdajalecId { get; set; }
    public string Prodajalec { get; set; } = "";
    public string Naslov { get; set; } = "";
    public string Opis { get; set; } = "";
    public decimal Cena { get; set; }
    public string Lokacija { get; set; } = "";
    public double Kvadratura { get; set; }
    public int SteviloSob { get; set; }
    public TipNepremicnine Tip { get; set; }
    public DateTime? DatumVselitve { get; set; }
    public bool JeOddano { get; set; }
    public int SteviloOgledov { get; set; }
    public DateTime DatumObjave { get; set; }
    public int SteviloPriljubljenih { get; set; }
    public double? PovprecnaOcena { get; set; }
    public int SteviloOcen { get; set; }
}

public class PrijavaOglasaDTO
{
    [Required, StringLength(1000, MinimumLength = 5)] public string Razlog { get; set; } = "";
}

public class PrijavaOglasaIzpisDTO
{
    public int Id { get; set; }
    public int OglasId { get; set; }
    public string NaslovOglasa { get; set; } = "";
    public int PrijaviteljId { get; set; }
    public string Prijavitelj { get; set; } = "";
    public string Razlog { get; set; } = "";
    public DateTime DatumPrijave { get; set; }
}

public class OcenaOglasaDTO
{
    [Range(1, 5)] public int Zvezdice { get; set; }
}
