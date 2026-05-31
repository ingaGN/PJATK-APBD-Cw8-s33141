namespace zadanie8.DTO;

public class CreateBedAssignmentResponseDto
{
    public int Id { get; set; }
    public string PatientPesel { get; set; } = null!;
    public DateTime From { get; set; }
    public DateTime? To { get; set; }
    public BedResponseDto Bed { get; set; } = null!;
}