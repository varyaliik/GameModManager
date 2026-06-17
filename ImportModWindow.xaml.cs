using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GameModManager
{
    public partial class ImportModWindow : Window
    {
        private readonly HashSet<string> _selectedTags = new();

        public string SelectedCategory => cmbCategory.Text.Trim();
        public string SelectedTags => _selectedTags.Count > 0 ? string.Join(", ", _selectedTags) : "";
        public string SelectedVersion => txtVersion.Text.Trim();

        private static readonly List<string> AllTags = new()
        {
            "Оружие", "Мобы", "Броня", "Инструменты", "Декор",
            "Еда", "Машины", "Магия", "Реалистичность", "RPG",
            "Индустриальные", "Блоки", "Руды", "Миры", "Интерфейс",
            "Постройки", "Хардкорные", "Оптимизация", "Хоррор"
        };

        public ImportModWindow()
        {
            InitializeComponent();
            cmbTags.ItemsSource = AllTags;
        }

        private void TagCheckBox_Checked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.DataContext is string tag)
                _selectedTags.Add(tag);
        }

        private void TagCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox cb && cb.DataContext is string tag)
                _selectedTags.Remove(tag);
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
