using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO; // Thư viện bắt buộc để đọc/ghi file

namespace PLCConnectApp
{
    public partial class MainWindow : Window
    {
        // Khai báo đối tượng trung tâm để giao tiếp PLC
        private ActUtlType _plc;

        private bool _isConnected = false;
        public MainWindow()
        {
            InitializeComponent();

            // Khởi tạo đối tượng
            _plc = new ActUtlType();
        }

        private void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Lấy Station Number từ UI
                if (int.TryParse(txtStationNumber.Text, out int stationNo))
                {
                    _plc.ActLogicalStationNumber = stationNo;

                    // Hàm Open() trả về 0 nếu thành công. Khác 0 là có lỗi.
                    int result = _plc.Open();
                    if (result == 0)
                    {
                        UpdateConnectionStatus(true);
                        WriteLog("CONNECT", $"Station: {stationNo}", "SUCCESS"); // <--- THÊM VÀO ĐÂY
                        MessageBox.Show("Kết nối PLC thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        WriteLog("CONNECT", $"Station: {stationNo}", $"FAILED (Code: 0x{result:X})"); // <--- THÊM VÀO ĐÂY
                        MessageBox.Show($"Lỗi kết nối! Mã lỗi: 0x{result:X}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Có lỗi ngoại lệ xảy ra: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDisconnect_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _plc.Close();
                UpdateConnectionStatus(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi ngắt kết nối: {ex.Message}");
            }
        }

        // Cập nhật lại hàm UpdateConnectionStatus ở bài trước một chút để set cờ
        private void UpdateConnectionStatus(bool isConnected)
        {
            _isConnected = isConnected; // Lưu trạng thái
            if (isConnected)
            {
                txtStatus.Text = "Connected";
                txtStatus.Foreground = Brushes.Green;
                btnConnect.IsEnabled = false;
                btnDisconnect.IsEnabled = true;
            }
            else
            {
                txtStatus.Text = "Disconnected";
                txtStatus.Foreground = Brushes.Red;
                btnConnect.IsEnabled = true;
                btnDisconnect.IsEnabled = false;
            }
        }
        // ==========================================
        // THÊM CODE XỬ LÝ READ / WRITE DƯỚI ĐÂY
        // ==========================================

        private void BtnRead_Click(object sender, RoutedEventArgs e)
        {
            if (!_isConnected)
            {
                MessageBox.Show("Vui lòng kết nối với PLC trước!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string address = txtAddress.Text.Trim();
            if (string.IsNullOrEmpty(address)) return;

            int readData = 0;
            // Gọi hàm MX Component để đọc
            int result = _plc.GetDevice(address, out readData);
            if (result == 0) 
            {
                txtValue.Text = readData.ToString();
                WriteLog("READ", $"Address: {address}", $"SUCCESS (Value = {readData})"); // <--- THÊM VÀO ĐÂY
            }
            else
            {
                WriteLog("READ", $"Address: {address}", $"FAILED (Code: 0x{result:X})"); // <--- THÊM VÀO ĐÂY
            }
        }

        private void BtnWrite_Click(object sender, RoutedEventArgs e)
        {
            if (!_isConnected)
            {
                MessageBox.Show("Vui lòng kết nối với PLC trước!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string address = txtAddress.Text.Trim();
            string valueStr = txtValue.Text.Trim();

            if (string.IsNullOrEmpty(address) || string.IsNullOrEmpty(valueStr))
            {
                MessageBox.Show("Vui lòng nhập đủ Address và Value!", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Chuyển chuỗi Value thành số nguyên (int)
            if (!int.TryParse(valueStr, out int writeData))
            {
                MessageBox.Show("Giá trị Value phải là số nguyên hợp lệ!", "Lỗi nhập liệu", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Ràng buộc logic thực tế: Nếu là BIT (tiếp điểm) thì chỉ được ghi 0 (OFF) hoặc 1 (ON)
            if (rbBit.IsChecked == true && (writeData != 0 && writeData != 1))
            {
                MessageBox.Show("Với thiết bị loại BIT (M, X, Y...), giá trị ghi chỉ được là 0 hoặc 1.", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Gọi hàm MX Component để ghi
            int result = _plc.SetDevice(address, writeData);

            if (result == 0)
            {
                MessageBox.Show($"Đã ghi giá trị {writeData} vào địa chỉ {address} thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show($"Lỗi Write! Mã lỗi: 0x{result:X}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        // Hàm ghi log tập trung
        private void WriteLog(string action, string detail, string status)
        {
            // 1. Tạo chuỗi format: [HH:mm:ss] [HÀNH ĐỘNG] Chi tiết -> Trạng thái
            string time = DateTime.Now.ToString("HH:mm:ss");
            string logMessage = $"[{time}] [{action,-10}] {detail,-30} -> {status}\n";

            // 2. Hiển thị lên UI (luôn cuộn xuống dòng mới nhất)
            txtLog.AppendText(logMessage);
            txtLog.ScrollToEnd();

            // 3. Ghi ra file
            try
            {
                // Lấy đường dẫn thư mục chứa file .exe đang chạy
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string logFolder = System.IO.Path.Combine(baseDir, "Logs");

                // Nếu chưa có thư mục Logs thì tạo mới
                if (!Directory.Exists(logFolder))
                {
                    Directory.CreateDirectory(logFolder);
                }

                // Tên file tự động phân loại theo ngày (VD: PLC_Log_2026-06-17.txt)
                string fileName = $"PLC_Log_{DateTime.Now:yyyy_MM_dd}.txt";
                string filePath = System.IO.Path.Combine(logFolder, fileName);

                // AppendAllText tự động mở file, ghi thêm vào cuối, và đóng file lại. 
                // Rất an toàn, không lo bị lock file như thao tác fopen trong C.
                File.AppendAllText(filePath, logMessage);
            }
            catch (Exception ex)
            {
                // Nếu lỗi ghi file (ví dụ đầy ổ cứng, mất quyền), in tạm lên UI
                txtLog.AppendText($"[{time}] [LOG_ERROR ] Không thể ghi file log: {ex.Message}\n");
            }
        }
    }
}