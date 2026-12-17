using Microsoft.Win32;
using stlink_gui;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace StlinkGui
{
    public class MemoryRow
    {
        public string Address { get; set; }
        public string Word0 { get; set; }
        public string Word1 { get; set; }
        public string Word2 { get; set; }
        public string Word3 { get; set; }
    }

    public partial class MainWindow : Window
    {
        private IntPtr _sl = IntPtr.Zero;
        private string _filename;

        private byte[] _flashMemory;
        private uint _flashBase;
        private uint _flashSize;

        private byte[] _fileMemory;
        private uint _fileBase;

        private bool _isBusy;
        private bool _isChipSupported;

        public ObservableCollection<MemoryRow> DeviceMemoryRows { get; } = new ObservableCollection<MemoryRow>();
        public ObservableCollection<MemoryRow> FileMemoryRows { get; } = new ObservableCollection<MemoryRow>();

        public MainWindow()
        {
            InitializeComponent();
            StlinkNative.wrap_init_chipids();

            devmem_treeview.ItemsSource = DeviceMemoryRows;
            filemem_treeview.ItemsSource = FileMemoryRows;

            AllowDrop = true;
            Drop += OnFileDrop;
            Closing += (s, e) => DisconnectInternal();

            SetDisconnectedState();

            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && File.Exists(args[args.Length - 1]))
            {
                var _ = LoadFileAsync(args[args.Length - 1]);
            }
        }

        // ==========================================
        // Вспомогательные методы UI
        // ==========================================

        private void ShowInfoMessage(string message, bool isError = true)
        {
            infobar_text.Text = message;
            if (isError)
            {
                infobar.Background = new SolidColorBrush(Color.FromRgb(0xFD, 0xE7, 0xE9));
                infobar.BorderBrush = new SolidColorBrush(Color.FromRgb(0xA8, 0x00, 0x00));
                infobar_text.Foreground = new SolidColorBrush(Color.FromRgb(0xA8, 0x00, 0x00));
            }
            else
            {
                infobar.Background = new SolidColorBrush(Color.FromRgb(0xDF, 0xF6, 0xDD));
                infobar.BorderBrush = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10));
                infobar_text.Foreground = new SolidColorBrush(Color.FromRgb(0x10, 0x7C, 0x10));
            }
            infobar.Visibility = Visibility.Visible;
        }

        private void OnInfoBarCloseClick(object sender, RoutedEventArgs e)
        {
            infobar.Visibility = Visibility.Collapsed;
        }

        private void SetSensitivity(bool enabled)
        {
            _isBusy = !enabled;
            bool connected = _sl != IntPtr.Zero;
            bool hasFile = !string.IsNullOrEmpty(_filename) && _fileMemory != null;

            open_button.IsEnabled = enabled;
            connect_button.IsEnabled = enabled && !connected;
            disconnect_button.IsEnabled = enabled && connected;
            flash_button.IsEnabled = enabled && connected && hasFile && _isChipSupported;
            reset_button.IsEnabled = enabled && connected;
            export_button.IsEnabled = enabled && connected && _flashMemory != null && _isChipSupported;
            erase_button.IsEnabled = enabled && connected && _isChipSupported;
        }

        private void SetDisconnectedState()
        {
            _isChipSupported = false;
            statusbar_text.Text = "Disconnected";
            chip_id_value.Text = "-";
            core_id_value.Text = "-";
            flash_size_value.Text = "-";
            ram_size_value.Text = "-";
            devmem_jmp_entry.IsEnabled = false;
            SetSensitivity(true);
        }

        private void PopulateMemoryGrid(ObservableCollection<MemoryRow> target, uint baseAddr, byte[] buffer)
        {
            target.Clear();
            if (buffer == null || buffer.Length == 0) return;

            for (int i = 0; i < buffer.Length; i += 16)
            {
                uint w0 = ReadUInt32Safe(buffer, i + 0);
                uint w1 = ReadUInt32Safe(buffer, i + 4);
                uint w2 = ReadUInt32Safe(buffer, i + 8);
                uint w3 = ReadUInt32Safe(buffer, i + 12);

                target.Add(new MemoryRow
                {
                    Address = string.Format("0x{0:X8}", baseAddr + (uint)i),
                    Word0 = string.Format("0x{0:X8}", w0),
                    Word1 = string.Format("0x{0:X8}", w1),
                    Word2 = string.Format("0x{0:X8}", w2),
                    Word3 = string.Format("0x{0:X8}", w3)
                });
            }
        }

        private static uint ReadUInt32Safe(byte[] buffer, int offset)
        {
            if (offset >= buffer.Length) return 0;
            if (offset + 4 <= buffer.Length) return BitConverter.ToUInt32(buffer, offset);

            byte[] padded = new byte[4];
            Buffer.BlockCopy(buffer, offset, padded, 0, buffer.Length - offset);
            return BitConverter.ToUInt32(padded, 0);
        }

        // ==========================================
        // 1. OPEN (Открытие файла и Drag-and-Drop)
        // ==========================================

        private void OnOpenClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialogWithLastDir();
        }

        private void OpenFileDialogWithLastDir()
        {
            var dlg = new OpenFileDialog
            {
                Title = "Open file",
                Filter = "Firmware files (*.bin;*.hex)|*.bin;*.hex|All files (*.*)|*.*"
            };

            if (!string.IsNullOrEmpty(_filename))
            {
                string dir = Path.GetDirectoryName(_filename);
                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                    dlg.InitialDirectory = dir;
            }

            if (dlg.ShowDialog() == true)
            {
                var _ = LoadFileAsync(dlg.FileName);
            }
        }

        private void OnFileDrop(object sender, DragEventArgs e)
        {
            if (_isBusy) return;
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0 && File.Exists(files[0]))
                {
                    var _ = LoadFileAsync(files[0]);
                }
            }
        }

        private async Task LoadFileAsync(string path)
        {
            _filename = path;
            FileMemoryRows.Clear();
            SetSensitivity(false);
            mem_notebook.SelectedIndex = 1;

            statusbar_text.Text = "Reading file...";
            progressbar.IsIndeterminate = true;
            progressbar.Visibility = Visibility.Visible;

            try
            {
                await Task.Run(() =>
                {
                    if (path.EndsWith(".hex", StringComparison.OrdinalIgnoreCase))
                    {
                        IntPtr memPtr;
                        uint size;
                        uint begin;
                        int res = StlinkNative.wrap_parse_ihex(path, out memPtr, out size, out begin);
                        if (res != 0 || memPtr == IntPtr.Zero)
                            throw new Exception("Cannot interpret the file as Intel-HEX");

                        try
                        {
                            byte[] data = new byte[size];
                            Marshal.Copy(memPtr, data, 0, (int)size);
                            _fileMemory = data;
                            _fileBase = begin;
                        }
                        finally
                        {
                            StlinkNative.wrap_free_mem(memPtr);
                        }
                    }
                    else
                    {
                        _fileMemory = File.ReadAllBytes(path);
                        _fileBase = 0;
                    }
                });

                filemem_tab.Header = Path.GetFileName(path);
                PopulateMemoryGrid(FileMemoryRows, _fileBase, _fileMemory);
                statusbar_text.Text = _sl != IntPtr.Zero ? "Connected" : "File loaded";
            }
            catch (Exception ex)
            {
                _filename = null;
                _fileMemory = null;
                ShowInfoMessage(ex.Message);
                statusbar_text.Text = "Error loading file";
            }
            finally
            {
                progressbar.Visibility = Visibility.Collapsed;
                SetSensitivity(true);
            }
        }

        private void OnNotebookSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.Source != mem_notebook || _isBusy) return;
            if (mem_notebook.SelectedIndex == 1 && string.IsNullOrEmpty(_filename))
            {
                OpenFileDialogWithLastDir();
            }
        }

        // ==========================================
        // 2. CONNECT / DISCONNECT
        // ==========================================

        private async void OnConnectClick(object sender, RoutedEventArgs e)
        {
            if (_sl != IntPtr.Zero) return;

            _sl = StlinkNative.wrap_open_usb();
            if (_sl == IntPtr.Zero)
            {
                ShowInfoMessage("Failed to connect to STLink.");
                return;
            }

            StlinkDevInfo info;
            StlinkNative.wrap_get_dev_info(_sl, out info);
            _flashBase = info.FlashBase;
            _flashSize = info.FlashSize;

            // check if this ID is described in .chip files
            bool hasValidName = !string.IsNullOrEmpty(info.DevType) &&
                    !info.DevType.Equals("unknown device", StringComparison.OrdinalIgnoreCase);
            _isChipSupported = hasValidName && info.FlashSize > 0;

            chip_id_value.Text = _isChipSupported ? info.DevType : string.Format("0x{0:X} (Unsupported)", info.ChipId);
            core_id_value.Text = string.Format("0x{0:X}", info.CoreId);
            flash_size_value.Text = info.FlashSize > 0 ? string.Format("{0} kB", info.FlashSize / 1024) : "Unknown";
            ram_size_value.Text = info.SramSize > 0 ? string.Format("{0} kB", info.SramSize / 1024) : "Unknown";

            if (!_isChipSupported)
            {
                devmem_jmp_entry.Text = string.Empty;
                devmem_jmp_entry.IsEnabled = false;
                statusbar_text.Text = "Connected (Unsupported chip)";

                ShowInfoMessage(string.Format(
                    "Unsupported chip (Chip ID: 0x{0:X}). Configuration file not found in 'chips' folder. Flash and Erase are disabled.",
                    info.ChipId));

                SetSensitivity(true);
                return;
            }

            devmem_jmp_entry.Text = string.Format("0x{0:X8}", info.FlashBase);
            devmem_jmp_entry.IsEnabled = true;
            await RefreshDeviceMemoryAsync();
        }
        private async Task RefreshDeviceMemoryAsync()
        {
            if (_sl == IntPtr.Zero) return;
            DeviceMemoryRows.Clear();
            SetSensitivity(false);
            mem_notebook.SelectedIndex = 0;
            statusbar_text.Text = "Reading memory...";
            progressbar.IsIndeterminate = false;
            progressbar.Value = 0;
            progressbar.Visibility = Visibility.Visible;

            await Task.Delay(100); // Даём МК стабилизироваться после сброса и очистить кэш Flash

            var progress = new Progress<double>(p => progressbar.Value = p * 100);
            bool success = await ReadDeviceFlashAsync(_flashBase, _flashSize, progress);
            progressbar.Visibility = Visibility.Collapsed;
            SetSensitivity(true);
            if (success)
            {
                PopulateMemoryGrid(DeviceMemoryRows, _flashBase, _flashMemory);
                statusbar_text.Text = "Connected";
            }
            else
            {
                ShowInfoMessage("Failed to read memory");
                statusbar_text.Text = "Read error";
            }
        }
        private Task<bool> ReadDeviceFlashAsync(uint flashBase, uint flashSize, IProgress<double> progress)
        {
            return Task.Run(() =>
            {
                const uint chunkSize = 1024;
                uint alignedSize = (flashSize + 3) & ~3u;
                byte[] buffer = new byte[alignedSize];
                byte[] chunk = new byte[chunkSize];
                for (uint off = 0; off < flashSize; off += chunkSize)
                {
                    uint nRead = Math.Min(chunkSize, flashSize - off);
                    if ((nRead & 3) != 0) nRead = (nRead + 4) & ~3u;
                    if (StlinkNative.wrap_read_flash_chunk(_sl, flashBase + off, chunk, (ushort)nRead) < 0)
                        return false;
                    Buffer.BlockCopy(chunk, 0, buffer, (int)off, (int)nRead);
                    if (progress != null)
                        progress.Report((double)(off + nRead) / flashSize);
                }
                _flashMemory = new byte[flashSize];
                Buffer.BlockCopy(buffer, 0, _flashMemory, 0, (int)flashSize);
                return true;
            });
        }
        private void OnDisconnectClick(object sender, RoutedEventArgs e)
        {
            DisconnectInternal();
            SetDisconnectedState();
        }
        private void DisconnectInternal()
        {
            if (_sl != IntPtr.Zero)
            {
                StlinkNative.wrap_close(_sl);
                _sl = IntPtr.Zero;
            }
        }
        // ==========================================
        // 3. FLASH (Прошивка устройства)
        // ==========================================
        private async void OnFlashClick(object sender, RoutedEventArgs e)
        {
            if (_sl == IntPtr.Zero || _fileMemory == null) return;
            var dialog = new FlashDialog(string.Format("0x{0:X8}", _flashBase)) { Owner = this };
            if (dialog.ShowDialog() != true) return;
            uint address;
            if (!TryParseHex(dialog.AddressText, out address))
            {
                ShowInfoMessage("Invalid hexstring");
                return;
            }
            if (address < _flashBase || address > _flashBase + _flashSize)
            {
                ShowInfoMessage("Invalid address");
                return;
            }
            if (address + (uint)_fileMemory.Length > _flashBase + _flashSize)
            {
                ShowInfoMessage("Binary overwrites flash");
                return;
            }
            SetSensitivity(false);
            statusbar_text.Text = "Writing to flash...";
            progressbar.IsIndeterminate = true;
            progressbar.Visibility = Visibility.Visible;
            byte[] dataToWrite = _fileMemory;
            int status = await Task.Run(() =>
            StlinkNative.wrap_write_flash(_sl, dataToWrite, (uint)dataToWrite.Length, address));
            progressbar.Visibility = Visibility.Collapsed;
            SetSensitivity(true);
            if (status < 0)
            {
                ShowInfoMessage("Failed to write to flash");
                statusbar_text.Text = "Flash failed";
            }
            else
            {
                ShowInfoMessage("Flash write successful", false);
                await RefreshDeviceMemoryAsync();
            }
        }
        // ==========================================
        // 4. RESET (Сброс МК)
        // ==========================================
        private void OnResetClick(object sender, RoutedEventArgs e)
        {
            if (_sl == IntPtr.Zero) return;
            StlinkNative.wrap_reset(_sl);
            statusbar_text.Text = "Device reset";
        }
        // ==========================================
        // 5. EXPORT (Сохранение дампа в файл)
        // ==========================================
        private async void OnExportClick(object sender, RoutedEventArgs e)
        {
            if (_flashMemory == null) return;
            var dlg = new SaveFileDialog
            {
                Title = "Save as",
                Filter = "Binary file (.bin)|.bin|All files (.)|.",
                FileName = "flash_dump.bin"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    byte[] dataToSave = _flashMemory;
                    string path = dlg.FileName;
                    await Task.Run(() => File.WriteAllBytes(path, dataToSave));
                    ShowInfoMessage("Export successful", false);
                }
                catch
                {
                    ShowInfoMessage("Failed to export flash");
                }
            }
        }
        // ==========================================
        // 6. ERASE (Полное стирание Flash)
        // ==========================================
        private async void OnEraseClick(object sender, RoutedEventArgs e)
        {
            if (_sl == IntPtr.Zero) return;
            var dialog = new EraseDialog { Owner = this };
            if (dialog.ShowDialog() != true) return;
            SetSensitivity(false);
            statusbar_text.Text = "Mass erasing flash...";
            progressbar.IsIndeterminate = true;
            progressbar.Visibility = Visibility.Visible;
            int status = await Task.Run(() => StlinkNative.wrap_erase_mass(_sl));
            progressbar.Visibility = Visibility.Collapsed;
            SetSensitivity(true);
            if (status < 0)
            {
                ShowInfoMessage("Failed to mass erase flash");
                statusbar_text.Text = "Erase failed";
            }
            else
            {
                ShowInfoMessage("Mass erased flash", false);
                await RefreshDeviceMemoryAsync();
            }
        }
        // ==========================================
        // 7. GOTO ADDRESS (Поиск по адресу в таблице)
        // ==========================================
        private void OnDevMemJumpKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _sl != IntPtr.Zero)
            {
                JumpToAddress(devmem_treeview, DeviceMemoryRows, devmem_jmp_entry.Text, _flashBase, _flashSize);
            }
        }
        private void OnFileMemJumpKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && _fileMemory != null)
            {
                JumpToAddress(filemem_treeview, FileMemoryRows, filemem_jmp_entry.Text, _fileBase, (uint)_fileMemory.Length);
            }
        }
        private void JumpToAddress(DataGrid grid, ObservableCollection<MemoryRow> rows, string hexText, uint baseAddr, uint size)
        {
            uint targetAddr;
            if (!TryParseHex(hexText, out targetAddr))
            {
                ShowInfoMessage("Invalid hexstring");
                return;
            }
            if (targetAddr < baseAddr || targetAddr > baseAddr + size)
            {
                ShowInfoMessage("Invalid address");
                return;
            }
            string alignedAddr = string.Format("0x{0:X8}", targetAddr & 0xFFFFFFF0);
            foreach (var row in rows)
            {
                if (row.Address == alignedAddr)
                {
                    grid.SelectedItem = row;
                    grid.ScrollIntoView(row);
                    return;
                }
            }
            ShowInfoMessage("Invalid address");
        }
        private static bool TryParseHex(string text, out uint result)
        {
            result = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            string cleaned = text.Trim();
            if (cleaned.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring(2);
            return uint.TryParse(cleaned, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out result);
        }
    }
}
