using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using zadanie8.DAK;
using zadanie8.DTO;
using zadanie8.Service;

namespace zadanie8.Controllers;

[ApiController ]
[Route("api/patients")]
public class PatientsController(HospitalDbContext context, IHospitalService service) : ControllerBase
{

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PatientResponseDto>>> GetPatients([FromQuery] string? search, CancellationToken ct)
    {
        var patients = await service.GetPatientsAsync(search, ct);
        return Ok(patients);
    }

}