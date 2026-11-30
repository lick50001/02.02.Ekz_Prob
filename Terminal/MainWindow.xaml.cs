using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Windows;
using Common;

namespace Terminal
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void UpdateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                TcpClient client = new TcpClient("127.0.0.1", 5000);
                NetworkStream stream = client.GetStream();
                StreamReader reader = new StreamReader(stream, Encoding.UTF8);

                string json = reader.ReadToEnd();

                reader.Close();
                client.Close();

                List<EventItem> events = JsonSerializer.Deserialize<List<EventItem>>(json);
                EventsGrid.ItemsSource = events;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось подключиться к парсеру: " + ex.Message);
            }
        }
    }
}
