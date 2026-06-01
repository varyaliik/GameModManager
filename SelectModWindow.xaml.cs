using System.Collections.Generic;
using System.Linq;
using System.Windows;
using GameModManager.Models;

namespace GameModManager
{
    public partial class SelectModWindow : Window
    {
        public Mod SelectedMod { get; private set; }

        public SelectModWindow(List<Mod> mods)
        {
            InitializeComponent();
            dgvMods.ItemsSource = mods;
        }

        private void btnOK_Click(object sender, RoutedEventArgs e)
        {
            SelectedMod = dgvMods.SelectedItem as Mod;
            if (SelectedMod == null)
            {
                MessageBox.Show("Выберите мод из списка.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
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
