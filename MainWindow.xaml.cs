using System.Windows;

namespace IndustrialMonitorV2
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnLoadHistory_Click(object sender, RoutedEventArgs e)
        {
            var vm = (ViewModels.MainViewModel)this.DataContext;
            vm.LoadHistoryData();
        }

        private void BtnLoadLogs_Click(object sender, RoutedEventArgs e)
        {
            var vm = (ViewModels.MainViewModel)this.DataContext;
            vm.LoadOperationLogs();
        }
    }
}