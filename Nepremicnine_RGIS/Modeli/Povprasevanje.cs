using System.ComponentModel.DataAnnotations;

public class Povprasevanje
{
    
    public int Id { get; set; }
    public int OglasId { get; set; }
    public Oglas Oglas { get; set; } = null!;
    public int KupecId { get; set; }
    public Uporabnik Kupec { get; set; } = null!;

    public DateTime DatumOddaje { get; set; } = DateTime.UtcNow;
    public bool JeZaprto { get; set; }
    public List<Sporocilo> Sporocila { get; set; } = new();
}