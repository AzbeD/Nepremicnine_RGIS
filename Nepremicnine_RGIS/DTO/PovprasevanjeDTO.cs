using System.ComponentModel.DataAnnotations;

public class PosljiPovprasevanjeDTO
{
    public int OglasId { get; set; }
    [Required, StringLength(2000, MinimumLength = 5)] public string Sporocilo { get; set; } = "";
}

public class NovoSporociloDTO
{
    [Required, StringLength(2000, MinimumLength = 1)] public string Vsebina { get; set; } = "";
}

public class SporociloDTO
{
    public int Id { get; set; }
    public int PosiljateljId { get; set; }
    public string Posiljatelj { get; set; } = "";
    public string Vsebina { get; set; } = "";
    public DateTime Cas { get; set; }
    public bool JePrebrano { get; set; }
}

public class PovprasevanjeDTO
{
    public int Id { get; set; }
    public int OglasId { get; set; }
    public string NaslovOglasa { get; set; } = "";
    public int NajemodajalecId { get; set; }
    public int KupecId { get; set; }
    public string Kupec { get; set; } = "";
    public DateTime DatumOddaje { get; set; }
    public bool JeZaprto { get; set; }
    public int SteviloNeprebranih { get; set; }
    public List<SporociloDTO> Sporocila { get; set; } = new();
}
