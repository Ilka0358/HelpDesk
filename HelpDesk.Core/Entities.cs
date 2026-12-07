using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core;

public enum Priority
{
    Low,
    Normal,
    High,
    Critical
}

public enum Status
{
    New,
    InProgress,
    Resolved,
    Closed,
    Cancelled
}

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message)
    {
    }
}

public class Ticket
{
    public int Id { get; set; }
    public int AuthorId { get; set; }
    public int EquipmentId { get; set; }
    public int? AssigneeId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Priority Priority { get; set; }
    public Status Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset SlaDeadline { get; set; }
    public List<StatusHistory> StatusHistory { get; set; } = new List<StatusHistory>();
}

public class StatusHistory
{
    public int TicketId { get; set; }
    public Status? FromStatus { get; set; }
    public Status ToStatus { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public int ChangedById { get; set; }
}

public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = "";
    public bool IsDeleted { get; set; }
}

public class Equipment
{
    public int Id { get; set; }
    public string InventoryNumber { get; set; } = "";
    public string Name { get; set; } = "";
}

public interface ITicketRepository
{
    Task<Ticket?> GetByIdAsync(int id);
    Task<List<Ticket>> GetAllAsync();
    Task<int> CreateAsync(Ticket t);
    Task UpdateAsync(Ticket t);
    Task AddHistoryAsync(StatusHistory h);
}

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(int id);
    Task<List<Employee>> GetAllAsync();
    Task SoftDeleteAsync(int id);
}

public interface IEquipmentRepository
{
    Task<List<Equipment>> GetAllAsync();
}

