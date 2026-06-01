using System.Windows;

namespace GameModManager
{
    public partial class CreateProfileWindow : Window
    {
        public string ProfileName => txtName.Text.Trim();
        public string ProfileDescription => txtDescription.Text.Trim();

        public CreateProfileWindow()
        {
            InitializeComponent();
        }

        private void txtName_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            btnOK.IsEnabled = !string.IsNullOrWhiteSpace(txtName.Text);
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("Введите название сборки.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            DialogResult = true;
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
