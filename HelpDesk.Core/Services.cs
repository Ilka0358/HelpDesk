using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HelpDesk.Core;

public class SlaCalculator
{
    public DateTimeOffset CalculateSlaDeadline(DateTimeOffset createdAt, Priority priority)
    {
        if (priority == Priority.Critical)
        {
            return createdAt.AddHours(4);
        }
        if (priority == Priority.High)
        {
            return createdAt.AddHours(8);
        }
        if (priority == Priority.Normal)
        {
            return createdAt.AddHours(24);
        }
        if (priority == Priority.Low)
        {
            return createdAt.AddHours(72);
        }

        throw new ArgumentOutOfRangeException("priority");
    }
}

public class StatusTransitionValidator
{
    public bool IsTransitionAllowed(Status from, Status to)
    {
        if (from == Status.New && to == Status.InProgress) return true;
        if (from == Status.New && to == Status.Cancelled) return true;
        if (from == Status.InProgress && to == Status.Resolved) return true;
        if (from == Status.InProgress && to == Status.Cancelled) return true;
        if (from == Status.Resolved && to == Status.Closed) return true;

        return false;
    }
}

public class TicketService
{
    private ITicketRepository _repo;
    private IEmployeeRepository _empRepo;
    private SlaCalculator _sla = new SlaCalculator();
    private StatusTransitionValidator _validator = new StatusTransitionValidator();

    public DateTimeOffset Now = DateTimeOffset.UtcNow;

    public TicketService(ITicketRepository repo, IEmployeeRepository empRepo = null!)
    {
        _repo = repo;
        _empRepo = empRepo;
    }

    public async Task<int> CreateTicketAsync(Ticket ticket)
    {
        if (ticket.Title == null || ticket.Title.Trim() == "")
        {
            throw new DomainException("Title не может быть пустым");
        }
        if (ticket.Title.Length > 200)
        {
            throw new DomainException("Title слишком длинный");
        }
        if (ticket.Description != null && ticket.Description.Length > 2000)
        {
            throw new DomainException("Description больше 2000 символов");
        }

        if (ticket.Priority != Priority.Low &&
            ticket.Priority != Priority.Normal &&
            ticket.Priority != Priority.High &&
            ticket.Priority != Priority.Critical)
        {
            throw new DomainException("Неизвестный приоритет");
        }

        ticket.CreatedAt = Now;
        ticket.Status = Status.New;

        ticket.SlaDeadline = _sla.CalculateSlaDeadline(Now, ticket.Priority);


        int newId = await _repo.CreateAsync(ticket);

        StatusHistory h = new StatusHistory();
        h.TicketId = newId;
        h.FromStatus = null;
        h.ToStatus = Status.New;
        h.ChangedAt = Now;
        h.ChangedById = ticket.AuthorId;

        await _repo.AddHistoryAsync(h);
        return newId;
    }

    public async Task AssignExecutorAsync(int ticketId, int employeeId)
    {
        var ticket = await _repo.GetByIdAsync(ticketId);
        if (ticket == null)
        {
            throw new NotFoundException("Заявка не найдена");
        }

        if (_empRepo != null)
        {
            var emp = await _empRepo.GetByIdAsync(employeeId);
            if (emp == null || emp.IsDeleted == true)
            {
                throw new NotFoundException("Сотрудник не найден");
            }
        }

        ticket.AssigneeId = employeeId;
        await _repo.UpdateAsync(ticket);
    }

    public async Task ChangeStatusAsync(int ticketId, Status newStatus, int userId = 1)
    {
        var ticket = await _repo.GetByIdAsync(ticketId);
        if (ticket == null)
        {
            throw new NotFoundException("Заявка не найдена");
        }

        bool allowed = _validator.IsTransitionAllowed(ticket.Status, newStatus);
        if (allowed == false)
        {
            throw new DomainException("Недопустимый переход статуса");
        }

        Status oldStatus = ticket.Status;
        ticket.Status = newStatus;
        await _repo.UpdateAsync(ticket);

        StatusHistory h = new StatusHistory();
        h.TicketId = ticket.Id;
        h.FromStatus = oldStatus;
        h.ToStatus = newStatus;
        h.ChangedAt = Now;
        h.ChangedById = userId;

        ticket.StatusHistory.Add(h);
        await _repo.AddHistoryAsync(h);
    }

    public async Task<List<Ticket>> GetOverdueTicketsAsync()
    {
        var all = await _repo.GetAllAsync();
        var overdue = new List<Ticket>();

        foreach (var t in all)
        {
            if (t.Status != Status.Closed && t.Status != Status.Cancelled && t.Status != Status.Resolved)
            {
                if (Now > t.SlaDeadline)
                {
                    overdue.Add(t);
                }
            }
        }

        return overdue;
    }

    public async Task<Dictionary<Status, int>> GetStatisticsAsync()
    {
        var all = await _repo.GetAllAsync();
        var stats = new Dictionary<Status, int>();

        Status[] allStatuses = { Status.New, Status.InProgress, Status.Resolved, Status.Closed, Status.Cancelled };

        foreach (Status status in allStatuses)
        {
            int count = 0;
            foreach (var t in all)
            {
                if (t.Status == status)
                {
                    count++;
                }
            }
            stats[status] = count;
        }

        return stats;
    }

    public async Task SoftDeleteEmployeeAsync(int employeeId)
    {
        if (_empRepo == null)
        {
            throw new DomainException("Нет репозитория сотрудников");
        }

        var emp = await _empRepo.GetByIdAsync(employeeId);
        if (emp == null)
        {
            throw new NotFoundException("Сотрудник не найден");
        }

        var all = await _repo.GetAllAsync();
        foreach (var t in all)
        {
            if (t.AssigneeId == employeeId && t.Status != Status.Closed && t.Status != Status.Cancelled)
            {
                throw new DomainException("У сотрудника есть незакрытые заявки");
            }
        }

        await _empRepo.SoftDeleteAsync(employeeId);
    }
}

