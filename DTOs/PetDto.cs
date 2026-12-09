namespace VetClinicSystem.DTOs;

public record PetDto(int Id, string Name, string Species, string? Breed, DateOnly BirthDate, decimal Weight, string? PhotoPath);