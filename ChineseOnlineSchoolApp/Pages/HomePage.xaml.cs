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
using ChineseOnlineSchoolApp.WindowsHomePage;

namespace ChineseOnlineSchoolApp.Pages
{
    /// <summary>
    /// Логика взаимодействия для HomePage.xaml
    /// </summary>
    public partial class HomePage : Page, INotifyPropertyChanged
    {
        public ObservableCollection<ActivityItem> Activities { get; private set; }

        public HomePage()
        {
            InitializeComponent();
            DataContext = this;
            Activities = new ObservableCollection<ActivityItem>();
            LoadActivities();
        }

        private void LoadActivities()
        {
            Activities.Clear();

            try
            {
                using (var context = new ChineseSchoolEntities())
                {
                    var studentEvents = context.Students
                        .Where(s => s.FullName != null)
                        .OrderByDescending(s => s.RegistrationDate)
                        .Take(5)
                        .Select(s => new ActivityItem
                        {
                            Title = $"Новый ученик: {s.FullName}",
                            Icon = "👤",
                            CreatedAt = s.RegistrationDate ?? DateTime.Today
                        })
                        .ToList();

                    var paymentEvents = context.Payments
                        .Where(p => p.Students != null && p.Students.FullName != null)
                        .OrderByDescending(p => p.PaymentDate ?? DateTime.MinValue)
                        .Take(5)
                        .Select(p => new ActivityItem
                        {
                            Title = $"Платеж {p.Students.FullName} на {p.Amount:N0} ₽",
                            Icon = "💰",
                            CreatedAt = p.PaymentDate ?? DateTime.Today
                        })
                        .ToList();

                    var courseEvents = context.Courses
                        .Where(c => c.Name != null)
                        .OrderByDescending(c => c.Id)
                        .Take(5)
                        .Select(c => new ActivityItem
                        {
                            Title = $"Курс обновлен: {c.Name}",
                            Icon = "📚",
                            CreatedAt = DateTime.Today
                        })
                        .ToList();

                    foreach (var activity in studentEvents.Concat(paymentEvents).Concat(courseEvents)
                                 .OrderByDescending(a => a.CreatedAt)
                                 .Take(8))
                    {
                        Activities.Add(activity);
                    }
                }
            }
            catch (Exception ex)
            {
                // Silently handle errors - page can still function without activities
                System.Diagnostics.Debug.WriteLine($"Error loading activities: {ex.Message}");
            }
        }

        private void BtnAddStudent_Click(object sender, RoutedEventArgs e)
        {
            var addStudentWindow = new AddStudentWindow();
            if (addStudentWindow.ShowDialog() == true)
            {
                LoadActivities();
            }
        }

        private void BtnAddCourse_Click(object sender, RoutedEventArgs e)
        {
            var addCourseWindow = new AddCourseWindow();
            if (addCourseWindow.ShowDialog() == true)
            {
                LoadActivities();
            }
        }

        private void BtnPayment_Click(object sender, RoutedEventArgs e)
        {
            var paymentWindow = new PaymentWindow();
            paymentWindow.ShowDialog();
            if (paymentWindow.HasChanges)
            {
                LoadActivities();
            }
        }

        private void BtnSchedule_Click(object sender, RoutedEventArgs e)
        {
            var scheduleWindow = new ScheduleWindow();
            scheduleWindow.ShowDialog();
            if (scheduleWindow.HasChanges)
            {
                LoadActivities();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class ActivityItem : INotifyPropertyChanged
    {
        private string _title;
        private string _icon;
        private DateTime _createdAt;

        public string Title
        {
            get => _title;
            set
            {
                _title = value;
                OnPropertyChanged();
            }
        }

        public string Icon
        {
            get => _icon;
            set
            {
                _icon = value;
                OnPropertyChanged();
            }
        }

        public DateTime CreatedAt
        {
            get => _createdAt;
            set
            {
                _createdAt = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(TimeAgo));
            }
        }

        public string TimeAgo => FormatTimeAgo(CreatedAt);

        private static string FormatTimeAgo(DateTime dateTime)
        {
            var span = DateTime.Now - dateTime;
            if (span.TotalMinutes < 1) return "только что";
            if (span.TotalMinutes < 60) return $"{(int)span.TotalMinutes} мин назад";
            if (span.TotalHours < 24) return $"{(int)span.TotalHours} ч назад";
            return dateTime.ToString("dd MMM");
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}