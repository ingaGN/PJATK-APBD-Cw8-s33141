using zadanie8.DTO;

namespace zadanie8.Service;

public interface IHospitalService
{
    Task<IEnumerable<PatientResponseDto>> GetPatientsAsync(string? search, CancellationToken cancellationToken);
}