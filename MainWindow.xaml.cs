using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace NetworkAnalyzer
{
    public partial class MainWindow : Window
    {
        private List<string> urlHistory = new List<string>();

        public MainWindow()
        {
            InitializeComponent();
            LoadNetworkInterfaces();
        }

        private void LoadNetworkInterfaces()
        {
            InterfacesList.Items.Clear();
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            
            foreach (var iface in interfaces)
            {
                InterfacesList.Items.Add(iface.Name);
            }
        }

        private void InterfacesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (InterfacesList.SelectedItem == null) return;

            string selectedName = InterfacesList.SelectedItem.ToString()!;
            var iface = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(i => i.Name == selectedName);

            if (iface == null) return;

            var sb = new StringBuilder();
            sb.AppendLine($"Имя: {iface.Name}");
            sb.AppendLine($"Описание: {iface.Description}");
            sb.AppendLine($"Тип: {iface.NetworkInterfaceType}");
            sb.AppendLine($"Состояние: {iface.OperationalStatus}");
            sb.AppendLine($"Скорость: {iface.Speed / 1_000_000} Мбит/с");
            sb.AppendLine($"MAC-адрес: {iface.GetPhysicalAddress()}");
            sb.AppendLine();

            var ipProps = iface.GetIPProperties();
            sb.AppendLine("IP-адреса:");
            
            foreach (var ip in ipProps.UnicastAddresses)
            {
                sb.AppendLine($"  {ip.Address} ({ip.Address.AddressFamily})");
                if (ip.IPv4Mask != null && ip.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    sb.AppendLine($"  Маска подсети: {ip.IPv4Mask}");
                }
            }

            InterfaceInfo.Text = sb.ToString();
        }

        private void AnalyzeUrl_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlInput.Text.Trim();
            if (string.IsNullOrEmpty(url)) return;

            try
            {
                if (!url.Contains("://"))
                    url = "http://" + url;

                Uri uri = new Uri(url);
                
                var sb = new StringBuilder();
                sb.AppendLine($"Схема (протокол): {uri.Scheme}");
                sb.AppendLine($"Хост: {uri.Host}");
                sb.AppendLine($"Порт: {uri.Port}");
                sb.AppendLine($"Путь: {uri.AbsolutePath}");
                sb.AppendLine($"Параметры запроса: {uri.Query}");
                sb.AppendLine($"Фрагмент: {uri.Fragment}");

                UrlComponents.Text = sb.ToString();

                // Определение типа адреса
                string addressType = DetermineAddressType(uri.Host);
                Results.Text = $"Тип адреса: {addressType}";

                // Добавление в историю
                if (!urlHistory.Contains(url))
                {
                    urlHistory.Add(url);
                    HistoryList.Items.Add(url);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка парсинга URL: {ex.Message}", "Ошибка", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PingHost_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlInput.Text.Trim();
            if (string.IsNullOrEmpty(url)) return;

            try
            {
                if (!url.Contains("://"))
                    url = "http://" + url;

                Uri uri = new Uri(url);
                string host = uri.Host;

                Ping ping = new Ping();
                PingReply reply = ping.Send(host, 3000);

                var sb = new StringBuilder();
                sb.AppendLine($"Ping {host}:");
                sb.AppendLine($"Статус: {reply.Status}");
                
                if (reply.Status == IPStatus.Success)
                {
                    sb.AppendLine($"Адрес: {reply.Address}");
                    sb.AppendLine($"Время отклика: {reply.RoundtripTime} мс");
                    sb.AppendLine($"TTL: {reply.Options?.Ttl}");
                }

                Results.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                Results.Text = $"Ошибка ping: {ex.Message}";
            }
        }

        private void DnsLookup_Click(object sender, RoutedEventArgs e)
        {
            string url = UrlInput.Text.Trim();
            if (string.IsNullOrEmpty(url)) return;

            try
            {
                if (!url.Contains("://"))
                    url = "http://" + url;

                Uri uri = new Uri(url);
                string host = uri.Host;

                IPHostEntry hostEntry = Dns.GetHostEntry(host);

                var sb = new StringBuilder();
                sb.AppendLine($"DNS информация для {host}:");
                sb.AppendLine($"Имя хоста: {hostEntry.HostName}");
                sb.AppendLine();
                sb.AppendLine("IP-адреса:");
                
                foreach (var ip in hostEntry.AddressList)
                {
                    sb.AppendLine($"  {ip} ({ip.AddressFamily})");
                }

                sb.AppendLine();
                sb.AppendLine("Псевдонимы:");
                foreach (var alias in hostEntry.Aliases)
                {
                    sb.AppendLine($"  {alias}");
                }

                Results.Text = sb.ToString();
            }
            catch (Exception ex)
            {
                Results.Text = $"Ошибка DNS запроса: {ex.Message}";
            }
        }

        private string DetermineAddressType(string host)
        {
            try
            {
                if (IPAddress.TryParse(host, out IPAddress? ipAddress))
                {
                    if (IPAddress.IsLoopback(ipAddress))
                        return "Loopback (локальный)";
                    
                    if (ipAddress.AddressFamily == AddressFamily.InterNetwork)
                    {
                        byte[] bytes = ipAddress.GetAddressBytes();
                        if (bytes[0] == 10 || 
                            (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                            (bytes[0] == 192 && bytes[1] == 168))
                            return "Частный (локальная сеть)";
                    }
                    
                    return "Публичный";
                }
                else
                {
                    return "Доменное имя";
                }
            }
            catch
            {
                return "Неизвестно";
            }
        }

        private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HistoryList.SelectedItem != null)
            {
                UrlInput.Text = HistoryList.SelectedItem.ToString();
            }
        }
    }
}
