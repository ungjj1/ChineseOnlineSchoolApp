using System;
using System.Windows;
using System.Windows.Controls;
using ChineseOnlineSchoolApp.Models;

namespace ChineseOnlineSchoolApp.WindowsHomePage
{
    /// <summary>
    /// Логика взаимодействия для AddStudentWindow.xaml
    /// </summary>
    public partial class AddStudentWindow : Window
    {
        private readonly ChineseSchoolEntities _context = new ChineseSchoolEntities();

        public AddStudentWindow()
        {
            InitializeComponent();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtFullName.Text))
            {
                MessageBox.Show("Пожалуйста, введите полное имя ученика.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var comboItem = CmbLevel.SelectedItem as ComboBoxItem;
            string selectedLevel;
            if (comboItem != null && comboItem.Content != null)
            {
                selectedLevel = comboItem.Content.ToString();
            }
            else
            {
                selectedLevel = "Beginner";
            }

            var student = new Students
            {
                FullName = TxtFullName.Text.Trim(),
                Phone = TxtPhone.Text.Trim(),
                Level = selectedLevel,
                RegistrationDate = DateTime.Now
            };

            _context.Students.Add(student);
            _context.SaveChanges();

            MessageBox.Show(string.Format("Ученик {0} успешно добавлен!", student.FullName), "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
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

