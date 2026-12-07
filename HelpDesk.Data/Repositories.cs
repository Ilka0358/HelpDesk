using HelpDesk.Core;
using HelpDesk.Data.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Data;

public class DbRepositories : ITicketRepository, IEmployeeRepository, IEquipmentRepository
{
    public async Task<Core.Ticket?> GetByIdAsync(int id)
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        List<Models.Ticket> tickets = await db.Tickets.ToListAsync();
        List<TicketStatusHistory> histories = await db.TicketStatusHistories.ToListAsync();

        foreach (Models.Ticket t in tickets)
        {
            if (t.Id == id)
            {
                return MakeTicket(t, histories);
            }
        }
        return null;
    }

    public async Task<List<Core.Ticket>> GetAllAsync()
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        List<Models.Ticket> tickets = await db.Tickets.ToListAsync();
        List<TicketStatusHistory> histories = await db.TicketStatusHistories.ToListAsync();

        List<Core.Ticket> result = new List<Core.Ticket>();
        foreach (Models.Ticket t in tickets)
        {
            result.Add(MakeTicket(t, histories));
        }
        return result;
    }

    public async Task<int> CreateAsync(Core.Ticket t)
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        Models.Ticket entity = new Models.Ticket();
        entity.AuthorId = t.AuthorId;
        entity.EquipmentId = t.EquipmentId;
        entity.AssigneeId = t.AssigneeId;
        entity.Title = t.Title;
        entity.Description = t.Description;
        entity.Priority = t.Priority.ToString();
        entity.Status = t.Status.ToString();
        entity.CreatedAt = t.CreatedAt.UtcDateTime;
        entity.SlaDeadline = t.SlaDeadline.UtcDateTime;

        db.Tickets.Add(entity);
        await db.SaveChangesAsync();

        t.Id = entity.Id;
        return entity.Id;
    }

    public async Task UpdateAsync(Core.Ticket t)
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        var tx = await db.Database.BeginTransactionAsync();

        List<Models.Ticket> list = await db.Tickets.ToListAsync();
        foreach (Models.Ticket entity in list)
        {
            if (entity.Id == t.Id)
            {
                entity.AssigneeId = t.AssigneeId;
                entity.Status = t.Status.ToString();
                await db.SaveChangesAsync();
            }
        }

        await tx.CommitAsync();
    }

    public async Task AddHistoryAsync(StatusHistory h)
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        TicketStatusHistory entity = new TicketStatusHistory();
        entity.TicketId = h.TicketId;
        if (h.FromStatus != null)
        {
            entity.FromStatus = h.FromStatus.ToString();
        }
        entity.ToStatus = h.ToStatus.ToString();
        entity.ChangedAt = h.ChangedAt.UtcDateTime;
        entity.ChangedById = h.ChangedById;

        db.TicketStatusHistories.Add(entity);
        await db.SaveChangesAsync();
    }

    async Task<Core.Employee?> IEmployeeRepository.GetByIdAsync(int id)
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        List<Models.Employee> list = await db.Employees.ToListAsync();

        foreach (Models.Employee e in list)
        {
            if (e.Id == id && e.IsDeleted == false)
            {
                Core.Employee emp = new Core.Employee();
                emp.Id = e.Id;
                emp.FullName = e.FullName;
                emp.IsDeleted = e.IsDeleted;
                return emp;
            }
        }
        return null;
    }

    async Task<List<Core.Employee>> IEmployeeRepository.GetAllAsync()
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        List<Models.Employee> list = await db.Employees.ToListAsync();

        List<Core.Employee> result = new List<Core.Employee>();
        foreach (Models.Employee e in list)
        {
            if (e.IsDeleted == false)
            {
                Core.Employee emp = new Core.Employee();
                emp.Id = e.Id;
                emp.FullName = e.FullName;
                emp.IsDeleted = e.IsDeleted;
                result.Add(emp);
            }
        }
        return result;
    }

    public async Task SoftDeleteAsync(int id)
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        var tx = await db.Database.BeginTransactionAsync();

        List<Models.Employee> list = await db.Employees.ToListAsync();
        foreach (Models.Employee e in list)
        {
            if (e.Id == id)
            {
                e.IsDeleted = true;
                await db.SaveChangesAsync();
            }
        }

        await tx.CommitAsync();
    }

    async Task<List<Core.Equipment>> IEquipmentRepository.GetAllAsync()
    {
        HelpDeskDbContext db = new HelpDeskDbContext();
        List<Models.Equipment> list = await db.Equipment.ToListAsync();

        List<Core.Equipment> result = new List<Core.Equipment>();
        foreach (Models.Equipment e in list)
        {
            if (e.IsDeleted == false)
            {
                Core.Equipment eq = new Core.Equipment();
                eq.Id = e.Id;
                eq.InventoryNumber = e.InventoryNumber;
                eq.Name = e.Name;
                result.Add(eq);
            }
        }
        return result;
    }

    private Core.Ticket MakeTicket(Models.Ticket t, List<TicketStatusHistory> histories)
    {
        Core.Ticket item = new Core.Ticket();
        item.Id = t.Id;
        item.AuthorId = t.AuthorId;
        item.EquipmentId = t.EquipmentId;
        item.AssigneeId = t.AssigneeId;
        item.Title = t.Title;
        item.Description = t.Description;
        item.Priority = (Priority)Enum.Parse(typeof(Priority), t.Priority);
        item.Status = (Status)Enum.Parse(typeof(Status), t.Status);
        item.CreatedAt = new DateTimeOffset(t.CreatedAt, TimeSpan.Zero);
        item.SlaDeadline = new DateTimeOffset(t.SlaDeadline, TimeSpan.Zero);

        foreach (TicketStatusHistory h in histories)
        {
            if (h.TicketId == t.Id)
            {
                StatusHistory hist = new StatusHistory();
                hist.TicketId = h.TicketId;
                if (h.FromStatus != null)
                {
                    hist.FromStatus = (Status)Enum.Parse(typeof(Status), h.FromStatus);
                }
                hist.ToStatus = (Status)Enum.Parse(typeof(Status), h.ToStatus);
                hist.ChangedAt = new DateTimeOffset(h.ChangedAt, TimeSpan.Zero);
                hist.ChangedById = h.ChangedById;
                item.StatusHistory.Add(hist);
            }
        }

        return item;
    }
}
