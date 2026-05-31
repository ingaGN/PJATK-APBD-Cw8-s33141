using Microsoft.EntityFrameworkCore;
using zadanie8.DAK;
using zadanie8.DTO;
using zadanie8.Exceptions;
using zadanie8.Models;

namespace zadanie8.Service;

public class HospitalService(HospitalDbContext context) : IHospitalService
{
    
    public async Task<IEnumerable<PatientResponseDto>> GetPatientsAsync(string? search, CancellationToken cancellationToken)
    {
        var query = context.Patients.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, pattern) ||
                EF.Functions.Like(p.LastName, pattern));
        }

        return await query
            .Select(p => new PatientResponseDto
            {
                Pesel = p.Pesel,
                FirstName = p.FirstName,
                LastName = p.LastName,
                Age = p.Age,
                Sex = p.Sex ? "Male" : "Female",
                Admissions = p.Admissions.Select(a => new AdmissionResponseDto
                {
                    Id = a.Id,
                    AdmissionDate = a.AdmissionDate,
                    DischargeDate = a.DischargeDate,
                    Ward = new WardResponseDto
                    {
                        Id = a.Ward.Id,
                        Name = a.Ward.Name,
                        Description = a.Ward.Description
                    }
                }).ToList(),
                BedAssignments = p.BedAssignments.Select(ba => new BedAssignmentResponseDto
                {
                    Id = ba.Id,
                    From = ba.From,
                    To = ba.To,
                    Bed = new BedResponseDto
                    {
                        Id = ba.Bed.Id,
                        BedType = new BedTypeResponseDto
                        {
                            Id = ba.Bed.BedType.Id,
                            Name = ba.Bed.BedType.Name,
                            Description = ba.Bed.BedType.Description
                        },
                        Room = new RoomResponseDto
                        {
                            Id = ba.Bed.Room.Id,
                            HasTv = ba.Bed.Room.HasTv,
                            Ward = new WardResponseDto
                            {
                                Id = ba.Bed.Room.Ward.Id,
                                Name = ba.Bed.Room.Ward.Name,
                                Description = ba.Bed.Room.Ward.Description
                            }
                        }
                    }
                }).ToList()
            })
            .ToListAsync(cancellationToken);
    }
    
    public async Task<CreateBedAssignmentResponseDto> CreateBedAssignmentAsync(
    string pesel,
    CreateBedAssignmentDto request)
{
    var patientExists = await context.Patients.AnyAsync(p => p.Pesel == pesel);

    if (!patientExists)
    {
        throw new NotFoundException($"Patient with PESEL '{pesel}' was not found.");
    }

    if (request.To.HasValue && request.To.Value <= request.From)
    {
        throw new BadRequestException("Field 'to' must be later than field 'from'.");
    }

    if (string.IsNullOrWhiteSpace(request.BedType))
    {
        throw new BadRequestException("Field 'bedType' is required.");
    }

    if (string.IsNullOrWhiteSpace(request.Ward))
    {
        throw new BadRequestException("Field 'ward' is required.");
    }

    var wardExists = await context.Wards.AnyAsync(w => w.Name == request.Ward);

    if (!wardExists)
    {
        throw new NotFoundException($"Ward '{request.Ward}' was not found.");
    }

    var bedTypeExists = await context.BedTypes.AnyAsync(bt => bt.Name == request.BedType);

    if (!bedTypeExists)
    {
        throw new NotFoundException($"Bed type '{request.BedType}' was not found.");
    }

    var requestedTo = request.To ?? DateTime.MaxValue;

    var bed = await context.Beds
        .Include(b => b.BedType)
        .Include(b => b.Room)
        .ThenInclude(r => r.Ward)
        .Where(b => b.BedType.Name == request.BedType && b.Room.Ward.Name == request.Ward)
        .Where(b => !b.BedAssignments.Any(ba =>
            ba.From < requestedTo &&
            (ba.To == null || ba.To > request.From)))
        .FirstOrDefaultAsync();

    if (bed is null)
    {
        throw new NotFoundException(
            $"No free bed of type '{request.BedType}' in ward '{request.Ward}' is available in the requested period.");
    }

    var assignment = new BedAssignment
    {
        PatientPesel = pesel,
        BedId = bed.Id,
        From = request.From,
        To = request.To
    };

    context.BedAssignments.Add(assignment);
    await context.SaveChangesAsync();

    return new CreateBedAssignmentResponseDto
    {
        Id = assignment.Id,
        PatientPesel = assignment.PatientPesel,
        From = assignment.From,
        To = assignment.To,
        Bed = new BedResponseDto
        {
            Id = bed.Id,
            BedType = new BedTypeResponseDto
            {
                Id = bed.BedType.Id,
                Name = bed.BedType.Name,
                Description = bed.BedType.Description
            },
            Room = new RoomResponseDto
            {
                Id = bed.Room.Id,
                HasTv = bed.Room.HasTv,
                Ward = new WardResponseDto
                {
                    Id = bed.Room.Ward.Id,
                    Name = bed.Room.Ward.Name,
                    Description = bed.Room.Ward.Description
                }
            }
        }
    };
}
    
}