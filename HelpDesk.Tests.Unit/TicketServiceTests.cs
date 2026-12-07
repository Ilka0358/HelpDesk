using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Xunit;
using HelpDesk.Core;

namespace HelpDesk.Tests.Unit;

//тестовый репозиторий
public class FakeTicketRepository : ITicketRepository, IEmployeeRepository
{
    public List<Ticket> Tickets = new List<Ticket>();
    public List<StatusHistory> History = new List<StatusHistory>();
    public List<Employee> Employees = new List<Employee>();
    private int _nextId = 1;

    public Task<Ticket?> GetByIdAsync(int id)
    {
        foreach (Ticket t in Tickets)
        {
            if (t.Id == id) return Task.FromResult<Ticket?>(t);
        }
        return Task.FromResult<Ticket?>(null);
    }

    public Task<List<Ticket>> GetAllAsync()
    {
        return Task.FromResult(Tickets);
    }

    public Task<int> CreateAsync(Ticket t)
    {
        t.Id = _nextId;
        _nextId = _nextId + 1;
        Tickets.Add(t);
        return Task.FromResult(t.Id);
    }

    public Task UpdateAsync(Ticket t)
    {
        return Task.CompletedTask;
    }

    public Task AddHistoryAsync(StatusHistory h)
    {
        History.Add(h);
        return Task.CompletedTask;
    }

    Task<Employee?> IEmployeeRepository.GetByIdAsync(int id)
    {
        foreach (Employee e in Employees)
        {
            if (e.Id == id && e.IsDeleted == false) return Task.FromResult<Employee?>(e);
        }
        return Task.FromResult<Employee?>(null);
    }

    Task<List<Employee>> IEmployeeRepository.GetAllAsync()
    {
        return Task.FromResult(Employees);
    }

    public Task SoftDeleteAsync(int id)
    {
        foreach (Employee e in Employees)
        {
            if (e.Id == id) e.IsDeleted = true;
        }
        return Task.CompletedTask;
    }
}

public class TicketServiceTests
{
    private DateTimeOffset _baseTime = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    //1–4. расчёт SLA для каждого из 4 приоритетов
    [Fact]
    public void SlaCalculator_Critical_Adds4Hours()
    {
        SlaCalculator calc = new SlaCalculator();
        DateTimeOffset deadline = calc.CalculateSlaDeadline(_baseTime, Priority.Critical);
        Assert.Equal(_baseTime.AddHours(4), deadline);
    }

    [Fact]
    public void SlaCalculator_High_Adds8Hours()
    {
        SlaCalculator calc = new SlaCalculator();
        DateTimeOffset deadline = calc.CalculateSlaDeadline(_baseTime, Priority.High);
        Assert.Equal(_baseTime.AddHours(8), deadline);
    }

    [Fact]
    public void SlaCalculator_Normal_Adds24Hours()
    {
        SlaCalculator calc = new SlaCalculator();
        DateTimeOffset deadline = calc.CalculateSlaDeadline(_baseTime, Priority.Normal);
        Assert.Equal(_baseTime.AddHours(24), deadline);
    }

    [Fact]
    public void SlaCalculator_Low_Adds72Hours()
    {
        SlaCalculator calc = new SlaCalculator();
        DateTimeOffset deadline = calc.CalculateSlaDeadline(_baseTime, Priority.Low);
        Assert.Equal(_baseTime.AddHours(72), deadline);
    }

    //5. создание заявки с корректными данными
    [Fact]
    public async Task CreateTicket_ValidData_CreatesWithNewStatusAndHistory()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo, repo);
        service.Now = _baseTime;

        Ticket t = new Ticket { AuthorId = 1, EquipmentId = 1, Priority = Priority.High, Title = "Сломался монитор" };
        int id = await service.CreateTicketAsync(t);

        Assert.Equal(1, id);
        Assert.Equal(Status.New, t.Status);
        Assert.Equal(_baseTime.AddHours(8), t.SlaDeadline);
        Assert.Single(repo.History);
    }

    //6. граничный тест: заголовок ровно 200 символов
    [Fact]
    public async Task CreateTicket_Title200Chars_Succeeds()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        string title200 = new string('A', 200);

        Ticket t = new Ticket { AuthorId = 1, EquipmentId = 1, Priority = Priority.Low, Title = title200 };
        int id = await service.CreateTicketAsync(t);

        Assert.Equal(1, id);
    }

    //7. граничный тест: заголовок 201 символ - DomainException
    [Fact]
    public async Task CreateTicket_Title201Chars_ThrowsDomainException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        string title201 = new string('A', 201);

        Ticket t = new Ticket { AuthorId = 1, EquipmentId = 1, Priority = Priority.Low, Title = title201 };

        await Assert.ThrowsAsync<DomainException>(() => service.CreateTicketAsync(t));
    }

    //8. негативный тест: пустой заголовок - DomainException
    [Fact]
    public async Task CreateTicket_EmptyTitle_ThrowsDomainException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);

        Ticket t = new Ticket { AuthorId = 1, EquipmentId = 1, Priority = Priority.Normal, Title = "" };

        await Assert.ThrowsAsync<DomainException>(() => service.CreateTicketAsync(t));
    }

    //9. негативный тест: описание > 2000 символов - DomainException
    [Fact]
    public async Task CreateTicket_DescriptionTooLong_ThrowsDomainException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        string longDesc = new string('B', 2001);

        Ticket t = new Ticket { AuthorId = 1, EquipmentId = 1, Priority = Priority.Normal, Title = "Тест", Description = longDesc };

        await Assert.ThrowsAsync<DomainException>(() => service.CreateTicketAsync(t));
    }

    //10. допустимый переход статуса New - InProgress с записью истории
    [Fact]
    public async Task ChangeStatus_NewToInProgress_UpdatesStatusAndWritesHistory()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        service.Now = _baseTime;

        Ticket t = new Ticket { Id = 1, Status = Status.New };
        repo.Tickets.Add(t);

        await service.ChangeStatusAsync(1, Status.InProgress, 2);

        Assert.Equal(Status.InProgress, t.Status);
        Assert.Single(repo.History);
        Assert.Equal(Status.New, repo.History[0].FromStatus);
        Assert.Equal(Status.InProgress, repo.History[0].ToStatus);
    }

    //11. недопустимый переход из финального статуса Closed - New
    [Fact]
    public async Task ChangeStatus_ClosedToNew_ThrowsDomainException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        repo.Tickets.Add(new Ticket { Id = 1, Status = Status.Closed });

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStatusAsync(1, Status.New));
    }

    // 2. недопустимый переход из Cancelled - InProgress
    [Fact]
    public async Task ChangeStatus_CancelledToInProgress_ThrowsDomainException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        repo.Tickets.Add(new Ticket { Id = 1, Status = Status.Cancelled });

        await Assert.ThrowsAsync<DomainException>(() => service.ChangeStatusAsync(1, Status.InProgress));
    }

    //13. попытка изменить статус несуществующей заявки - NotFoundException
    [Fact]
    public async Task ChangeStatus_UnknownTicketId_ThrowsNotFoundException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);

        await Assert.ThrowsAsync<NotFoundException>(() => service.ChangeStatusAsync(999, Status.InProgress));
    }

    //14. определение просроченных заявок (GetOverdueTicketsAsync)
    [Fact]
    public async Task GetOverdueTickets_ReturnsOnlyExpiredActiveTickets()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo);
        service.Now = _baseTime.AddHours(10);

        //просрочена и активна, должна попасть в результат
        repo.Tickets.Add(new Ticket { Id = 1, Status = Status.InProgress, SlaDeadline = _baseTime.AddHours(8) });
        //просрочена, но уже закрыта, НЕ должна попасть
        repo.Tickets.Add(new Ticket { Id = 2, Status = Status.Closed, SlaDeadline = _baseTime.AddHours(8) });
        //ещё не просрочена, НЕ должна попасть
        repo.Tickets.Add(new Ticket { Id = 3, Status = Status.New, SlaDeadline = _baseTime.AddHours(24) });

        List<Ticket> overdue = await service.GetOverdueTicketsAsync();

        Assert.Single(overdue);
        Assert.Equal(1, overdue[0].Id);
    }

    //15. запрет мягкого удаления сотрудника при наличии незакрытых заявок
    [Fact]
    public async Task SoftDeleteEmployee_HasOpenTickets_ThrowsDomainException()
    {
        FakeTicketRepository repo = new FakeTicketRepository();
        TicketService service = new TicketService(repo, repo);

        repo.Employees.Add(new Employee { Id = 2, FullName = "Петров П.П.", IsDeleted = false });
        repo.Tickets.Add(new Ticket { Id = 1, AssigneeId = 2, Status = Status.InProgress });

        await Assert.ThrowsAsync<DomainException>(() => service.SoftDeleteEmployeeAsync(2));
    }
}
