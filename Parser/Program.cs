using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using Common;

namespace Parser
{
    internal class Program
    {
        static List<EventItem> cachedEvents = new List<EventItem>();
        static HttpClient httpClient = new HttpClient();

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Trace.Listeners.Add(new TextWriterTraceListener("parser_log.txt"));
            Trace.AutoFlush = true;

            httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");

            Console.Write("Введите интервал обновления (в секундах): ");
            int intervalSec = int.Parse(Console.ReadLine());

            Console.Write("Введите дату НАЧАЛА (например 01.11.2026): ");
            DateTime dateFrom = DateTime.Parse(Console.ReadLine());

            Console.Write("Введите дату ОКОНЧАНИЯ (например 31.12.2026): ");
            DateTime dateTo = DateTime.Parse(Console.ReadLine());
            dateTo = dateTo.AddHours(23).AddMinutes(59);

            Thread serverThread = new Thread(StartTcpServer);
            serverThread.Start();

            while (true)
            {
                Console.WriteLine("\nНачинаю сбор событий...");
                List<EventItem> allEvents = ParseVisitPerm();

                List<EventItem> filtered = new List<EventItem>();
                foreach (EventItem ev in allEvents)
                {
                    if (ev.Date <= dateTo && ev.DateEnd >= dateFrom)
                    {
                        filtered.Add(ev);
                    }
                }

                cachedEvents = filtered;

                Console.WriteLine("Готово! Найдено событий: " + filtered.Count);
                for (int i = 0; i < filtered.Count; i++)
                {
                    EventItem ev = filtered[i];
                    Console.WriteLine("- " + ev.Title + " (" + ev.DateText + ")");
                }

                Thread.Sleep(intervalSec * 1000);
            }
        }

        static List<EventItem> ParseVisitPerm()
        {
            List<EventItem> result = new List<EventItem>();
            string url = "https://visitperm.ru/api/rest-component/tour.portal/events/list/?SITE_ID=s1&page=1&limit=50";

            try
            {
                HttpResponseMessage response = httpClient.GetAsync(url).Result;
                string content = response.Content.ReadAsStringAsync().Result;

                Trace.WriteLine("=== VisitPerm ===");
                Trace.WriteLine("Status: " + response.StatusCode);
                Trace.WriteLine("Content: " + content);

                JsonDocument doc = JsonDocument.Parse(content);
                JsonElement list = doc.RootElement.GetProperty("data").GetProperty("list");
                CultureInfo ru = new CultureInfo("ru-RU");

                foreach (JsonElement item in list.EnumerateArray())
                {
                    EventItem ev = new EventItem();
                    ev.Title = item.GetProperty("title").GetString();
                    ev.Description = item.GetProperty("previewText").GetString();
                    ev.DateText = item.GetProperty("displayDate").GetString();
                    ev.City = item.GetProperty("city").GetString();
                    ev.Source = "VisitPerm";
                    ev.Link = "https://visitperm.ru" + item.GetProperty("link").GetString();

                    try
                    {
                        string fromStr = item.GetProperty("activeFromDate").GetString();
                        ev.Date = DateTime.Parse(fromStr, ru);
                    }
                    catch { }

                    try
                    {
                        string toStr = item.GetProperty("activeToDate").GetString();
                        ev.DateEnd = DateTime.Parse(toStr, ru);
                    }
                    catch
                    {
                        ev.DateEnd = ev.Date;
                    }

                    result.Add(ev);
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine("Ошибка VisitPerm: " + ex.Message);
                Console.WriteLine("Ошибка VisitPerm: " + ex.Message);
            }

            return result;
        }

        static void StartTcpServer()
        {
            TcpListener listener = new TcpListener(IPAddress.Any, 5000);
            listener.Start();
            Console.WriteLine("TCP-сервер запущен на порту 5000...");

            while (true)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    NetworkStream stream = client.GetStream();
                    StreamWriter writer = new StreamWriter(stream, Encoding.UTF8);

                    string json = JsonSerializer.Serialize(cachedEvents);
                    writer.Write(json);
                    writer.Flush();

                    writer.Close();
                    client.Close();

                    Console.WriteLine("Отправлено клиенту событий: " + cachedEvents.Count);
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Ошибка TCP: " + ex.Message);
                }
            }
        }
    }
}
