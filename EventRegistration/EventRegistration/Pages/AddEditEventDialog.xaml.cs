using EventRegistration.Pages;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace EventRegistration.Pages
{
    public partial class AddEditEventDialog : Window
    {
        public AdminEventItem Event { get; private set; }
        private bool _isEditMode = false;

        public AddEditEventDialog(AdminEventItem eventToEdit)
        {
            InitializeComponent();

            if (eventToEdit != null)
            {
                _isEditMode = true;
                Event = eventToEdit;
                Title = "✏️ Редактирование мероприятия";
                TxtTitle.Text = "✏️ Редактирование мероприятия";

                // Заполняем форму данными
                TxtEventTitle.Text = eventToEdit.Title;
                TxtDescription.Text = eventToEdit.Description;
                TxtDate.Text = eventToEdit.Date;
                TxtLocation.Text = eventToEdit.Location;
                TxtMaxParticipants.Text = eventToEdit.MaxParticipants.ToString();

                // Выбираем тип в ComboBox
                for (int i = 0; i < ComboType.Items.Count; i++)
                {
                    var item = ComboType.Items[i] as ComboBoxItem;
                    if (item != null && item.Content.ToString() == eventToEdit.Type)
                    {
                        ComboType.SelectedIndex = i;
                        break;
                    }
                }
            }
            else
            {
                Event = new AdminEventItem();
            }
        }

        private void TxtDate_GotFocus(object sender, RoutedEventArgs e)
        {
            // Подсказка по формату даты
            if (string.IsNullOrEmpty(TxtDate.Text))
            {
                TxtDate.Text = "дд.мм.гггг";
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(TxtEventTitle.Text))
            {
                MessageBox.Show("❌ Введите название мероприятия!", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtEventTitle.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtDate.Text))
            {
                MessageBox.Show("❌ Введите дату проведения!", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtDate.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtLocation.Text))
            {
                MessageBox.Show("❌ Введите место проведения!", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtLocation.Focus();
                return;
            }

            if (ComboType.SelectedItem == null)
            {
                MessageBox.Show("❌ Выберите тип мероприятия!", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ComboType.Focus();
                return;
            }

            if (!int.TryParse(TxtMaxParticipants.Text, out int maxParticipants) || maxParticipants <= 0)
            {
                MessageBox.Show("❌ Введите корректное количество участников!", "Ошибка валидации",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtMaxParticipants.Focus();
                return;
            }

            // Сохраняем данные
            Event.Title = TxtEventTitle.Text.Trim();
            Event.Description = TxtDescription.Text.Trim();
            Event.Date = TxtDate.Text.Trim();
            Event.Location = TxtLocation.Text.Trim();
            Event.Type = (ComboType.SelectedItem as ComboBoxItem)?.Content?.ToString();
            Event.MaxParticipants = maxParticipants;

            // Если новое мероприятие - генерируем ID
            if (!_isEditMode)
            {
                Event.Id = DateTime.Now.Millisecond; // Временный ID (в БД будет автоинкремент)
                Event.RegisteredCount = 0;
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Закрытие по Esc
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                DialogResult = false;
                Close();
            }
        }
    }
}