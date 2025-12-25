using System;
using System.Windows;
using ChineseOnlineSchoolApp.Models;

namespace ChineseOnlineSchoolApp.WindowsHomePage
{
    /// <summary>
    /// Логика взаимодействия для AddCourseWindow.xaml
    /// </summary>
    public partial class AddCourseWindow : Window
    {
        private readonly ChineseSchoolEntities _context = new ChineseSchoolEntities();

        public AddCourseWindow()
        {
            InitializeComponent();
        }

        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtCourseName.Text))
            {
                MessageBox.Show("Пожалуйста, введите название курса.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal price;
            if (!decimal.TryParse(TxtPrice.Text, out price) || price < 0)
            {
                MessageBox.Show("Пожалуйста, введите корректную цену.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var course = new Courses
            {
                Name = TxtCourseName.Text.Trim(),
                Price = price
            };

            _context.Courses.Add(course);
            _context.SaveChanges();

            var lessonTitle = TxtLessonTitle.Text?.Trim();
            var durationText = TxtLessonDuration.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(lessonTitle))
            {
                int duration;
                if (!int.TryParse(durationText, out duration) || duration <= 0)
                {
                    duration = 60;
                }

                var lesson = new Lessons
                {
                    CourseId = course.Id,
                    Title = lessonTitle,
                    Duration = duration
                };

                _context.Lessons.Add(lesson);
                _context.SaveChanges();
            }

            MessageBox.Show(string.Format("Курс {0} успешно создан!", course.Name), "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            this.DialogResult = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _context.Dispose();
        }
    }
}

