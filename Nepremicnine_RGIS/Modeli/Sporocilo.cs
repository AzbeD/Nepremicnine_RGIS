public class Sporocilo
{
    public int Id { get; set; }
    public int PovprasevanjeId { get; set; }
    public Povprasevanje Povprasevanje { get; set; } = null!;
    public int PosiljateljId { get; set; }
    public Uporabnik Posiljatelj { get; set; } = null!;

    public string Vsebina { get; set; } = "";
    public DateTime Cas { get; set; } = DateTime.UtcNow;
    public bool JePrebrano { get; set; }
}
