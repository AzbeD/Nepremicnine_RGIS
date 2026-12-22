using System.ComponentModel.DataAnnotations;

public class RegistracijaDTO
{
    [Required] public string UporabniskoIme {get; set; } = "";
    [Required, MinLength(8)] public string Geslo {get; set; } = "";
}

public class PrijavaDTO
{
    [Required] public string UporabniskoIme {get; set; } = "";
    [Required] public string Geslo {get; set; } = "";
}

public class UrediProfilDTO
{
    [Required] public string UporabniskoIme { get; set; } = "";
}

public class SpremembaGeslaDTO
{
    [Required] public string StaroGeslo { get; set; } = "";
    [Required, MinLength(8)] public string NovoGeslo { get; set; } = "";
}

public class OcenaUporabnikaDTO
{
    required public OcenaOglasa OcenaOglasa { get; set; }
}