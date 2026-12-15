using System.ComponentModel.DataAnnotations;

public class OceniNajemodajalcaDTO
{
    [Required] [Range(1,5)] public int Zvezdice { get; set; }
}