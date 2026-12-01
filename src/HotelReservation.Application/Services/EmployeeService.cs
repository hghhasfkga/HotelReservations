using System.Linq.Expressions;
using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Application.Interfaces;
using HotelReservation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Application.Services;

public sealed class EmployeeService : IEmployeeService
{
    private static readonly Expression<Func<Employee, EmployeeDto>> Project = e => new EmployeeDto(
        e.Id,
        e.FirstName,
        e.LastName,
        e.Position,
        e.Phone,
        e.IsActive,
        e.UserId,
        e.CreatedAt);

    private static readonly Dictionary<string, Expression<Func<Employee, object>>> SortMap = new()
    {
        ["id"] = x => x.Id,
        ["name"] = x => x.LastName,
        ["position"] = x => x.Position,
        ["active"] = x => x.IsActive,
        ["created"] = x => x.CreatedAt
    };

    private readonly IUnitOfWork _unitOfWork;

    public EmployeeService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<PagedResult<EmployeeDto>> GetAllAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var source = _unitOfWork.Repository<Employee>()
            .Query()
            .Search(query.Search, x => x.FirstName, x => x.LastName, x => x.Position, x => x.Phone ?? string.Empty)
            .OrderBy(x => x.Id)
            .Sort(query.SortBy, query.Descending, SortMap)
            .Select(Project);

        return await source.ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        => await _unitOfWork.Repository<Employee>()
            .Query()
            .Where(x => x.Id == id)
            .Select(Project)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var employee = new Employee
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Position = request.Position.Trim(),
            Phone = request.Phone,
            IsActive = request.IsActive
        };

        var repository = _unitOfWork.Repository<Employee>();
        await repository.AddAsync(employee, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(employee);
    }

    public async Task UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Employee>();
        var employee = await repository.GetByIdAsync(id, cancellationToken)
                       ?? throw new AppException("Employé introuvable.");

        employee.FirstName = request.FirstName.Trim();
        employee.LastName = request.LastName.Trim();
        employee.Position = request.Position.Trim();
        employee.Phone = request.Phone;
        employee.IsActive = request.IsActive;

        repository.Update(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var repository = _unitOfWork.Repository<Employee>();
        var employee = await repository.GetByIdAsync(id, cancellationToken)
                       ?? throw new AppException("Employé introuvable.");

        repository.Remove(employee);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static EmployeeDto Map(Employee e) => new(
        e.Id, e.FirstName, e.LastName, e.Position, e.Phone, e.IsActive, e.UserId, e.CreatedAt);
}
