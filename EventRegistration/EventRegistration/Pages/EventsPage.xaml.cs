using EventRegistration.AppData;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace EventRegistration.Pages
{
    // Модель мероприятия для отображения
    public class EventItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Date { get; set; }
        public string Location { get; set; }
        public string Type { get; set; }
        public int MaxParticipants { get; set; }
        public int RegisteredCount { get; set; }
        public int AvailableSpots => MaxParticipants - RegisteredCount;

        // Цвет для отображения количества мест
        public Brush SpotsColor
        {
            get
            {
                if (AvailableSpots <= 0) return new SolidColorBrush(Color.FromRgb(231, 76, 60)); // Красный
                if (AvailableSpots <= 5) return new SolidColorBrush(Color.FromRgb(243, 156, 18)); // Оранжевый
                return new SolidColorBrush(Color.FromRgb(46, 204, 113)); // Зеленый
            }
        }

        // Можно ли подать заявку
        public bool CanApply => AvailableSpots > 0 && string.IsNullOrEmpty(UserStatus);

        // Статус заявки пользователя
        public string UserStatus { get; set; } // "", "На рассмотрении", "Одобрено", "Отклонено"

        // Видимость статуса
        public Visibility StatusVisibility => string.IsNullOrEmpty(UserStatus) ? Visibility.Collapsed : Visibility.Visible;
    }

    public partial class EventsPage : Page
    {
        // Список всех мероприятий (потом загрузим из БД)
        private ObservableCollection<EventItem> _allEvents;
        private ObservableCollection<EventItem> _filteredEvents;

        public EventsPage()
        {
            InitializeComponent();
            LoadEvents();
        }

        private void LoadEvents()
        {
            _allEvents = new ObservableCollection<EventItem>();

            try
            {
                using (var conn = Connect.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT e.Id, e.Title, e.Description, e.StartDate, e.MaxParticipants,
                        l.Name as Location, et.Name as Type,
                        ISNULL((SELECT COUNT(*) FROM Requests r 
                                WHERE r.EventId = e.Id AND r.StatusId = 2), 0) as RegisteredCount
                 FROM [Events] e
                 JOIN Locations l ON e.LocationId = l.Id
                 JOIN EventTypes et ON e.EventTypeId = et.Id
                 WHERE e.StartDate >= GETDATE()
                 ORDER BY e.StartDate";
                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            _allEvents.Add(new EventItem
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("Id")),
                                Title = reader.GetString(reader.GetOrdinal("Title")),
                                Description = reader.GetString(reader.GetOrdinal("Description")),
                                Date = reader.GetDateTime(reader.GetOrdinal("StartDate")).ToString("dd.MM.yyyy HH:mm"),
                                Location = reader.GetString(reader.GetOrdinal("Location")),
                                Type = reader.GetString(reader.GetOrdinal("Type")),
                                MaxParticipants = reader.GetInt32(reader.GetOrdinal("MaxParticipants")),
                                RegisteredCount = reader.GetInt32(reader.GetOrdinal("RegisteredCount"))
                            });
                        }
                    }
                }

                Console.WriteLine($"✓ Загружено {_allEvents.Count} мероприятий из БД");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки мероприятий: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            _filteredEvents = new ObservableCollection<EventItem>(_allEvents);
            EventsList.ItemsSource = _filteredEvents;
            CheckNoEvents();
        }

        // Поиск по названию
        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterEvents();
        }

        // Фильтр по типу
        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            FilterEvents();
        }

        // Фильтрация списка
        private void FilterEvents()
        {
            // Проверка на null
            if (_allEvents == null)
                return;

            string searchText = TxtSearch?.Text?.ToLower() ?? "";
            string selectedType = (ComboType?.SelectedItem as ComboBoxItem)?.Content?.ToString();

            var filtered = _allEvents.Where(ev =>
            {
                bool matchesSearch = string.IsNullOrEmpty(searchText) ||
                                     ev.Title.ToLower().Contains(searchText) ||
                                     ev.Description.ToLower().Contains(searchText);

                bool matchesType = selectedType == null ||
                                   selectedType == "Все типы" ||
                                   ev.Type == selectedType;

                return matchesSearch && matchesType;
            });

            _filteredEvents = new ObservableCollection<EventItem>(filtered);
            EventsList.ItemsSource = _filteredEvents;
            CheckNoEvents();
        }

        // Сброс фильтров
        private void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Text = "";
            ComboType.SelectedIndex = 0;
            FilterEvents();
        }

        // Проверка: есть ли мероприятия
        private void CheckNoEvents()
        {
            LblNoEvents.Visibility = (_filteredEvents.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
        }

        // Кнопка "Подать заявку"
        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            int eventId = (int)button.Tag;

            // Находим мероприятие
            var eventItem = _allEvents.FirstOrDefault(ev => ev.Id == eventId);
            if (eventItem == null) return;

            // Проверка: есть ли места
            if (eventItem.AvailableSpots <= 0)
            {
                MessageBox.Show("К сожалению, места на это мероприятие закончились!",
                    "Нет мест", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка: не подавал ли уже заявку
            if (CheckExistingRequest(eventId))
            {
                MessageBox.Show($"Вы уже подали заявку на это мероприятие!\n\nСтатус можно проверить в разделе «Мои заявки».",
                    "Заявка уже существует", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // Подтверждение подачи заявки
            var result = MessageBox.Show(
                $"Вы хотите подать заявку на мероприятие:\n\n«{eventItem.Title}»\n\nДата: {eventItem.Date}\nМесто: {eventItem.Location}",
                "Подтверждение заявки",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                // 🔹 СОХРАНЯЕМ В БАЗУ ДАННЫХ
                if (SaveRequestToDatabase(eventId, CurrentUser.User.Id))
                {
                    MessageBox.Show("✅ Ваша заявка успешно отправлена!\n\nСтатус можно проверить в разделе «Мои заявки».",
                        "Заявка отправлена", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Обновляем статус в интерфейсе
                    eventItem.RegisteredCount++;

                    // Перезагружаем список
                    FilterEvents();
                }
                else
                {
                    MessageBox.Show("❌ Произошла ошибка при сохранении заявки.\n\nПопробуйте позже.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Проверка существующей заявки
        private bool CheckExistingRequest(int eventId)
        {
            try
            {
                using (var conn = Connect.GetConnection())
                {
                    conn.Open();
                    string query = @"SELECT COUNT(*) FROM Requests 
                             WHERE UserId = @UserId AND EventId = @EventId";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUser.User.Id);
                        cmd.Parameters.AddWithValue("@EventId", eventId);

                        int count = (int)cmd.ExecuteScalar();
                        return count > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка проверки заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Сохранение заявки в БД
        private bool SaveRequestToDatabase(int eventId, int userId)
        {
            try
            {
                using (var conn = Connect.GetConnection())
                {
                    conn.Open();
                    string query = @"INSERT INTO Requests (UserId, EventId, RequestDate, StatusId, ManagerComment)
                             VALUES (@UserId, @EventId, GETDATE(), 1, NULL)";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@EventId", eventId);

                        int rowsAffected = cmd.ExecuteNonQuery();
                        return rowsAffected > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка сохранения заявки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Кнопка "Назад"
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Nav.MainFrame?.Navigate(new MainPage());
        }
    }
}