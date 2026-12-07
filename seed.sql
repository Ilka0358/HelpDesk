INSERT INTO equipment (inventory_number, name, department) VALUES
('INV-001', 'Ноутбук Lenovo ThinkPad', 'Бухгалтерия'),
('INV-002', 'Принтер HP LaserJet', 'Отдел кадров'),
('INV-003', 'Сервер Dell PowerEdge', 'ИТ-отдел');

INSERT INTO employees (full_name, position, department) VALUES
('Иванов Иван Иванович', 'Бухгалтер', 'Бухгалтерия'),
('Петров Пётр Петрович', 'Системный администратор', 'ИТ-отдел'),
('Сидорова Анна Сергеевна', 'Инженер техподдержки', 'ИТ-отдел');

INSERT INTO tickets (author_id, equipment_id, assignee_id, title, description, priority, status, created_at, sla_deadline) VALUES
(1, 1, NULL, 'Не включается ноутбук', 'При нажатии кнопки питания индикатор мигает и гаснет.', 'High', 'New', NOW() - INTERVAL '1 hour', NOW() + INTERVAL '7 hours'),
(1, 2, 2, 'Замятие бумаги в принтере', 'Постоянно застревает бумага в лотке №2.', 'Normal', 'InProgress', NOW() - INTERVAL '5 hours', NOW() + INTERVAL '19 hours'),
(2, 3, 3, 'Перегрев сервера', 'Температура процессора выше нормы.', 'Critical', 'Resolved', NOW() - INTERVAL '3 hours', NOW() + INTERVAL '1 hour'),
(1, 1, 2, 'Установка ПО', 'Установить офисный пакет.', 'Low', 'Closed', NOW() - INTERVAL '3 days', NOW()),
(1, 2, NULL, 'Замена картриджа', 'Ошибочная заявка, картридж заменили сами.', 'Low', 'Cancelled', NOW() - INTERVAL '2 days', NOW() + INTERVAL '1 day');

INSERT INTO ticket_status_history (ticket_id, from_status, to_status, changed_at, changed_by_id) VALUES
(1, NULL, 'New', NOW() - INTERVAL '1 hour', 1),
(2, NULL, 'New', NOW() - INTERVAL '5 hours', 1),
(2, 'New', 'InProgress', NOW() - INTERVAL '4 hours', 2),
(3, NULL, 'New', NOW() - INTERVAL '3 hours', 2),
(3, 'New', 'InProgress', NOW() - INTERVAL '2 hours', 3),
(3, 'InProgress', 'Resolved', NOW() - INTERVAL '30 minutes', 3),
(4, NULL, 'New', NOW() - INTERVAL '3 days', 1),
(4, 'New', 'InProgress', NOW() - INTERVAL '2 days', 2),
(4, 'InProgress', 'Resolved', NOW() - INTERVAL '1 day', 2),
(4, 'Resolved', 'Closed', NOW() - INTERVAL '12 hours', 1);
