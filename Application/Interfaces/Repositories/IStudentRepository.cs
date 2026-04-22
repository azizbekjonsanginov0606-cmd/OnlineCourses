using Domain.Entities;

namespace Application.Interfaces.Repositories;


public interface IStudentRepository
{
    Task<List<ApplicationUser>> GetAllStudentsAsync();
}
