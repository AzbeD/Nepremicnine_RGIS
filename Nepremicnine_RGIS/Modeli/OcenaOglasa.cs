public class OcenaOglasa
{
    public int Id { get; set; }
    public int AvtorId { get; set; }
    public Uporabnik Avtor { get; set; } = null!;
    public int OglasId { get; set; }
    public Oglas Oglas { get; set; } = null!;
    public int Zvezdice { get; set; } // 1-5
    public DateTime DatumOcene { get; set; } = DateTime.UtcNow;
}

