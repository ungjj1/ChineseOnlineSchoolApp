using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using ChineseOnlineSchoolApp.Models;

namespace ChineseOnlineSchoolApp.WindowsHomePage
{
    /// <summary>
    /// Логика взаимодействия для ScheduleWindow.xaml
    /// </summary>
    public partial class ScheduleWindow : Window, INotifyPropertyChanged
    {
        private readonly ChineseSchoolEntities _context = new ChineseSchoolEntities();
        private int? _editingScheduleId;
        private bool _isInitializing = true;

        public ObservableCollection<ScheduleRow> ScheduleItems { get; } = new ObservableCollection<ScheduleRow>();
        public bool HasChanges { get; private set; }

        public ScheduleWindow(int? scheduleId = null)
        {
            InitializeComponent();

            DataContext = this;
            LoadStudents();
            DatePickerSchedule.SelectedDate = DateTime.Today;

            LoadSchedule();
            _isInitializing = false;

            if (scheduleId.HasValue)
            {
                FocusSchedule(scheduleId.Value);
            }
        }

        private void LoadStudents()
        {
            var students = _context.Students
                .OrderBy(s => s.FullName)
                .ToList();

            StudentCombo.ItemsSource = students;
        }

        private void LoadSchedule()
        {
            var query = _context.Schedule.Include(s => s.Students).AsQueryable();

            var selection = (CmbWeekFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (selection == "Текущая неделя")
            {
                var start = StartOfWeek(DateTime.Today);
                var end = start.AddDays(7);
                query = query.Where(s => DbFunctions.TruncateTime(s.LessonDate) >= start && DbFunctions.TruncateTime(s.LessonDate) < end);
            }
            else if (selection == "Следующая неделя")
            {
                var start = StartOfWeek(DateTime.Today).AddDays(7);
                var end = start.AddDays(7);
                query = query.Where(s => DbFunctions.TruncateTime(s.LessonDate) >= start && DbFunctions.TruncateTime(s.LessonDate) < end);
            }

            var items = query
                .OrderBy(s => s.LessonDate)
                .ToList()
                .Select(s => new ScheduleRow
                {
                    Id = s.Id,
                    LessonDate = s.LessonDate,
                    StudentName = s.Students?.FullName ?? "—",
                    Topic = s.Topic
                })
                .ToList();

            ScheduleItems.Clear();
            foreach (var item in items)
            {
                ScheduleItems.Add(item);
            }

            ScheduleDataGrid.ItemsSource = ScheduleItems;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            var student = StudentCombo.SelectedItem as Students;
            if (student == null)
            {
                MessageBox.Show("Выберите ученика.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(TopicTextBox.Text))
            {
                MessageBox.Show("Введите тему занятия.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!DatePickerSchedule.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TimeSpan time;
            if (!TimeSpan.TryParse(TimeTextBox.Text, out time))
            {
                MessageBox.Show("Введите время в формате чч:мм.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var lessonDate = DatePickerSchedule.SelectedDate.Value.Date + time;

            if (_editingScheduleId.HasValue)
            {
                var entity = _context.Schedule.FirstOrDefault(s => s.Id == _editingScheduleId.Value);
                if (entity == null)
                {
                    MessageBox.Show("Запись не найдена.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                entity.StudentId = student.Id;
                entity.Topic = TopicTextBox.Text.Trim();
                entity.LessonDate = lessonDate;
            }
            else
            {
                var entity = new Models.Schedule
                {
                    StudentId = student.Id,
                    Topic = TopicTextBox.Text.Trim(),
                    LessonDate = lessonDate
                };
                _context.Schedule.Add(entity);
            }

            _context.SaveChanges();
            HasChanges = true;
            ResetForm();
            LoadSchedule();
        }

        private void BtnResetForm_Click(object sender, RoutedEventArgs e)
        {
            ResetForm();
        }

        private void ResetForm()
        {
            _editingScheduleId = null;
            StudentCombo.SelectedIndex = -1;
            TopicTextBox.Text = string.Empty;
            DatePickerSchedule.SelectedDate = DateTime.Today;
            TimeTextBox.Text = "10:00";
        }

        private void CmbWeekFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isInitializing)
                return;

            LoadSchedule();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadSchedule();
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var selected = ScheduleDataGrid.SelectedItem as ScheduleRow;
            if (selected == null)
            {
                MessageBox.Show("Выберите занятие для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var entity = _context.Schedule.FirstOrDefault(s => s.Id == selected.Id);
            if (entity == null)
            {
                MessageBox.Show("Запись уже удалена.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show("Удалить занятие?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                _context.Schedule.Remove(entity);
                _context.SaveChanges();
                HasChanges = true;
                ResetForm();
                LoadSchedule();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ScheduleDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = ScheduleDataGrid.SelectedItem as ScheduleRow;
            if (selected == null)
            {
                return;
            }

            var entity = _context.Schedule.Include(s => s.Students).FirstOrDefault(s => s.Id == selected.Id);
            if (entity == null)
            {
                return;
            }

            _editingScheduleId = entity.Id;
            StudentCombo.SelectedValue = entity.StudentId;
            TopicTextBox.Text = entity.Topic;
            DatePickerSchedule.SelectedDate = entity.LessonDate.Date;
            TimeTextBox.Text = entity.LessonDate.ToString("HH:mm");
        }

        private void FocusSchedule(int id)
        {
            ScheduleDataGrid.SelectedItem = ScheduleItems.FirstOrDefault(s => s.Id == id);
            if (ScheduleDataGrid.SelectedItem != null)
            {
                ScheduleDataGrid.ScrollIntoView(ScheduleDataGrid.SelectedItem);
            }
        }

        private DateTime StartOfWeek(DateTime date)
        {
            var diff = (7 + (date.DayOfWeek - DayOfWeek.Monday)) % 7;
            return date.AddDays(-1 * diff).Date;
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context.Dispose();
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public class ScheduleRow
        {
            public int Id { get; set; }
            public DateTime LessonDate { get; set; }
            public string StudentName { get; set; }
            public string Topic { get; set; }
        }
    }
}
