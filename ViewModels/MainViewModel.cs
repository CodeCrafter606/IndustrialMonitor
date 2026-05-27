using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data.SQLite;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;

namespace IndustrialMonitorV2.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private ObservableCollection<OperationLogEntry> _operationLogs = new ObservableCollection<OperationLogEntry>();
        public ObservableCollection<OperationLogEntry> OperationLogs
        {
            get => _operationLogs;
            set { _operationLogs = value; OnPropertyChanged(); }
        }
        private DispatcherTimer _timer;
        private string _status = "状态：待机中";
        private double _temperature = 25.0;
        private bool _isAlarm = false;
        // 在类中添加一个字段
        private bool _isConnected = false;
        private double _alarmThreshold = 80.0;
        private ObservableCollection<TemperatureRecord> _temperatureLogs = new ObservableCollection<TemperatureRecord>();
        private PlotModel _plotModel;

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        public double Temperature
        {
            get => _temperature;
            set { _temperature = value; OnPropertyChanged(); }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        public bool IsAlarm
        {
            get => _isAlarm;
            set { _isAlarm = value; OnPropertyChanged(); }
        }

        public double AlarmThreshold
        {
            get => _alarmThreshold;
            set { _alarmThreshold = value; OnPropertyChanged(); }
        }

        public ObservableCollection<TemperatureRecord> TemperatureLogs
        {
            get => _temperatureLogs;
            set { _temperatureLogs = value; OnPropertyChanged(); }
        }

        public PlotModel PlotModel
        {
            get => _plotModel;
            set { _plotModel = value; OnPropertyChanged(); }
        }

        public MainViewModel()
        {
            try { DatabaseHelper.Initialize(); } catch { }
            InitializePlotModel();
            StartTimer();
        }

        private void InitializePlotModel()
        {
            PlotModel = new PlotModel { Title = "温度实时曲线" };

            // X轴：时间，显示最近30秒
            var xAxis = new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                IntervalType = DateTimeIntervalType.Seconds,
                StringFormat = "HH:mm:ss",
                Title = "时间"
            };
            PlotModel.Axes.Add(xAxis);

            // Y轴：温度
            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Minimum = 0,
                Maximum = 100,
                Title = "温度 (℃)"
            };
            PlotModel.Axes.Add(yAxis);

            // 曲线
            var lineSeries = new LineSeries
            {
                Title = "温度",
                StrokeThickness = 2,
                Color = OxyColor.FromRgb(0, 255, 136),
                MarkerType = MarkerType.Circle,
                MarkerSize = 3,
                MarkerFill = OxyColor.FromRgb(0, 255, 136)
            };
            PlotModel.Series.Add(lineSeries);
        }

        private int _dataCount = 0;

        private void StartTimer()
        {
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromSeconds(1);
            _timer.Tick += (s, e) => ReadData();
            _timer.Start();
        }

        // 修改 ReadData() 方法
        private void ReadData()
        {
            try
            {
                ushort[] registers = SimpleModbusReader.ReadHoldingRegisters("127.0.0.1", 502, 1, 0, 1);
                double temp = registers[0];
                // ... (更新界面和存储逻辑不变)
                _isConnected = true; // 标记连接成功
            }
            catch (Exception ex)
            {
                // 如果之前是连接状态，现在断开了，记录一条日志
                if (_isConnected)
                {
                    DatabaseHelper.Log("连接断开，尝试重连...");
                }
                _isConnected = false;
                Status = "状态：通信失败，正在重连...";
            }
        }

        private void UpdatePlot(double newValue)
        {
            if (PlotModel?.Series[0] is LineSeries series)
            {
                series.Points.Add(new DataPoint(DateTimeAxis.ToDouble(DateTime.Now), newValue));

                // 只保留最近30个点，保持曲线滚动
                if (series.Points.Count > 30)
                {
                    series.Points.RemoveAt(0);
                }

                // 刷新X轴范围，显示最近30秒
                if (PlotModel.Axes[0] is DateTimeAxis xAxis)
                {
                    xAxis.Minimum = DateTimeAxis.ToDouble(DateTime.Now.AddSeconds(-30));
                    xAxis.Maximum = DateTimeAxis.ToDouble(DateTime.Now.AddSeconds(5));
                }

                PlotModel.InvalidatePlot(true);
            }
        }

        private void CheckAlarm(double temperature)
        {
            if (temperature > AlarmThreshold)
            {
                IsAlarm = true;
                DatabaseHelper.Log($"温度过高报警！当前温度：{temperature:F1}℃"); // ← 插入这一行
                Status = $"状态：⚠️ 温度过高！当前温度：{temperature:F1}℃，阈值：{AlarmThreshold}℃";
            }
            else
            {
                IsAlarm = false;
                DatabaseHelper.Log("温度恢复正常，报警解除。"); // ← 插入这一行
            }
        }
        public void LoadOperationLogs()
        {
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IndustrialMonitor.db");
            string connectionString = $"Data Source={dbPath};Version=3;";
            var logs = new ObservableCollection<OperationLogEntry>();

            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                string sql = "SELECT Message, Timestamp FROM OperationLog ORDER BY Id DESC LIMIT 50;";
                using (var command = new SQLiteCommand(sql, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        logs.Add(new OperationLogEntry
                        {
                            Message = reader.GetString(0),
                            Timestamp = reader.GetDateTime(1).ToString("yyyy-MM-dd HH:mm:ss")
                        });
                    }
                }
            }
            OperationLogs = logs;
        }
        public void LoadHistoryData()
        {
            string dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "IndustrialMonitor.db");
            string connectionString = $"Data Source={dbPath};Version=3;";
            var records = new ObservableCollection<TemperatureRecord>();

            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();
                string sql = "SELECT Value, Timestamp FROM TemperatureLog ORDER BY Id DESC LIMIT 50;";
                using (var command = new SQLiteCommand(sql, connection))
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        records.Add(new TemperatureRecord
                        {
                            Value = reader.GetDouble(0),
                            Timestamp = reader.GetDateTime(1).ToString("yyyy-MM-dd HH:mm:ss")
                        });
                    }
                }
            }
            TemperatureLogs = records;
        }
    }
    public class OperationLogEntry
    {
        public string Message { get; set; }
        public string Timestamp { get; set; }
    }
    public class TemperatureRecord
    {
        public double Value { get; set; }
        public string Timestamp { get; set; }
    }
}