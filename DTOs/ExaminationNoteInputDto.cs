using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.DTOs;

public class ExaminationNoteInputDto
{
    [Required(ErrorMessage = "Muayene notu zorunludur.")]
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    public string Text { get; set; } = string.Empty;
}