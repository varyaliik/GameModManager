using System.Collections.Generic;
using System.Windows;
using GameModManager.Models;

namespace GameModManager
{
    public partial class LogsWindow : Window
    {
        public LogsWindow(List<OperationLog> logs)
        {
            InitializeComponent();
            dgvLogs.ItemsSource = logs;
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
