using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using HelpDesk.Core;
using HelpDesk.Data;

namespace HelpDesk.App;

public partial class MainWindow : Window
{
    private DbRepositories _repo = new DbRepositories();
    private TicketService _service;
    private List<Ticket> _allTickets = new List<Ticket>();

    public MainWindow()
    {
        InitializeComponent();
        _service = new TicketService(_repo, _repo);

        Status[] statuses = { Status.New, Status.InProgress, Status.Resolved, Status.Closed, Status.Cancelled };
        FilterStatusBox.Items.Add("Все");
        foreach (Status s in statuses)
        {
            FilterStatusBox.Items.Add(s);
            NewStatusBox.Items.Add(s);
        }
        FilterStatusBox.SelectedIndex = 0;
        NewStatusBox.SelectedIndex = 1;

        Priority[] priorities = { Priority.Low, Priority.Normal, Priority.High, Priority.Critical };
        FilterPriorityBox.Items.Add("Все");
        foreach (Priority p in priorities)
        {
            FilterPriorityBox.Items.Add(p);
            CreatePriorityBox.Items.Add(p);
        }
        FilterPriorityBox.SelectedIndex = 0;
        CreatePriorityBox.SelectedIndex = 1;

        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await RefreshAllData();
    }

    private async Task RefreshAllData()
    {
        try
        {
            _allTickets = await _repo.GetAllAsync();
            ApplyFilters();

            IEmployeeRepository empRepo = _repo;
            List<Employee> employees = await empRepo.GetAllAsync();

            FillExecutorsList(employees);

            IEquipmentRepository eqRepo = _repo;
            List<Equipment> equipments = await eqRepo.GetAllAsync();
            CreateEquipmentBox.ItemsSource = equipments;
            if (equipments.Count > 0) CreateEquipmentBox.SelectedIndex = 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка загрузки данных: " + ex.Message);
        }
    }

    private void FillExecutorsList(List<Employee> employees)
    {
        if (employees.Count == 0)
        {
            employees = null!;
        }

        string firstAdmin = employees[0].FullName;

        EmployeesGrid.ItemsSource = employees;
        AssignEmployeeBox.ItemsSource = employees;
        CreateAuthorBox.ItemsSource = employees;

        AssignEmployeeBox.SelectedIndex = 0;
        CreateAuthorBox.SelectedIndex = 0;
    }

    private void ApplyFilters()
    {
        if (TicketsGrid == null) return;

        List<Ticket> filtered = new List<Ticket>();
        foreach (Ticket t in _allTickets)
        {
            bool statusOk = true;
            if (FilterStatusBox.SelectedItem is Status st)
            {
                if (t.Status != st) statusOk = false;
            }

            bool priorityOk = true;
            if (FilterPriorityBox.SelectedItem is Priority pr)
            {
                if (t.Priority != pr) priorityOk = false;
            }

            if (statusOk && priorityOk)
            {
                filtered.Add(t);
            }
        }

        TicketsGrid.ItemsSource = filtered;
    }

    private void FilterChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilters();
    }

    private void ResetFilters_Click(object sender, RoutedEventArgs e)
    {
        FilterStatusBox.SelectedIndex = 0;
        FilterPriorityBox.SelectedIndex = 0;
        ApplyFilters();
    }

    private async void CreateTicket_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Ticket t = new Ticket();
            t.AuthorId = (int)CreateAuthorBox.SelectedValue;
            t.EquipmentId = (int)CreateEquipmentBox.SelectedValue;
            t.Priority = (Priority)CreatePriorityBox.SelectedItem;
            t.Title = CreateTitleBox.Text;
            t.Description = CreateDescBox.Text;

            _service.Now = DateTimeOffset.UtcNow;
            int newId = await _service.CreateTicketAsync(t);

            MessageBox.Show("Заявка №" + newId + " успешно создана!");
            CreateTitleBox.Text = "";
            CreateDescBox.Text = "";
            await RefreshAllData();
        }
        catch (DomainException ex)
        {
            MessageBox.Show(ex.Message, "Ошибка проверки данных");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка: " + ex.Message);
        }
    }

    private async void ChangeStatus_Click(object sender, RoutedEventArgs e)
    {
        if (TicketsGrid.SelectedItem is not Ticket selected)
        {
            MessageBox.Show("Выберите заявку в таблице.");
            return;
        }

        try
        {
            Status nextStatus = (Status)NewStatusBox.SelectedItem;
            _service.Now = DateTimeOffset.UtcNow;
            await _service.ChangeStatusAsync(selected.Id, nextStatus);

            MessageBox.Show("Статус заявки изменён на " + nextStatus);
            await RefreshAllData();
        }
        catch (DomainException ex)
        {
            MessageBox.Show(ex.Message, "Запрещённый переход");
        }
        catch (NotFoundException ex)
        {
            MessageBox.Show(ex.Message, "Не найдено");
        }
    }

    private async void AssignEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (TicketsGrid.SelectedItem is not Ticket selected)
        {
            MessageBox.Show("Выберите заявку в таблице.");
            return;
        }

        try
        {
            int empId = (int)AssignEmployeeBox.SelectedValue;
            await _service.AssignExecutorAsync(selected.Id, empId);

            MessageBox.Show("Исполнитель назначен!");
            await RefreshAllData();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка");
        }
    }

    private async void DeleteEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (EmployeesGrid.SelectedItem is not Employee emp)
        {
            MessageBox.Show("Выберите сотрудника в таблице.");
            return;
        }

        try
        {
            await _service.SoftDeleteEmployeeAsync(emp.Id);
            MessageBox.Show("Сотрудник помечен как удалённый.");
            await RefreshAllData();
        }
        catch (DomainException ex)
        {
            MessageBox.Show(ex.Message, "Удаление запрещено");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message);
        }
    }

    private async void LoadReport_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _service.Now = DateTimeOffset.UtcNow;
            Dictionary<Status, int> stats = await _service.GetStatisticsAsync();
            List<Ticket> overdue = await _service.GetOverdueTicketsAsync();

            string text = "кол-во заявко по статусам\n";
            foreach (var pair in stats)
            {
                text = text + pair.Key + ": " + pair.Value + " шт.\n";
            }

            text = text + "\nпросроченный заявки (" + overdue.Count + " шт.)\n";
            foreach (Ticket t in overdue)
            {
                text = text + "№" + t.Id + " | " + t.Title + " (срок был: " + t.SlaDeadline.ToString("dd.MM HH:mm") + ")\n";
            }

            ReportOutputBox.Text = text;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Ошибка формирования отчёта: " + ex.Message);
        }
    }
}