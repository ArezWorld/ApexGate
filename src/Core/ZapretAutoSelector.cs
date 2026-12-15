using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;

namespace VpnZapretTray
{
    public sealed class AutoSelectResult
    {
        public bool Success;
        public bool Cancelled;
        public string Strategy = "";
        public double Mbps;
        public int Tested;
        public string Error = "";
    }

    /// <summary>
    /// Перебирает стратегии zapret, включает каждую и измеряет скорость
    /// загрузки через системный трафик. Возвращает лучшую по Мбит/с.
    /// </summary>
    public static class ZapretAutoSelector
    {
        private const string SpeedUrl =
            "https://speed.cloudflare.com/__down?bytes=1500000&r=";

        public static AutoSelectResult Run(Settings settings, ZapretManager zapret,
            Action<int, int, string, double> progress, CancellationToken token)
        {
            AutoSelectResult result = new AutoSelectResult();
            List<string> files = zapret.ListStrategies();

            if (files.Count == 0)
            {
                result.Error = "Стратегии zapret не найдены.";
                return result;
            }

            string original = settings.Strategy;
            bool wasRunning = zapret.IsRunning;
            string bestName = null;
            double bestMbps = -1.0;
            List<string> log = new List<string>();

            try
            {
                for (int i = 0; i < files.Count; i++)
                {
                    token.ThrowIfCancellationRequested();

                    string file = files[i];
                    string name = Path.GetFileNameWithoutExtension(file);
                    settings.Strategy = Path.GetFileName(file);

                    double mbps = 0;

                    try
                    {
                        zapret.Enable();
                        token.ThrowIfCancellationRequested();
                        mbps = Measure(token);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        Log.Warn("Автоподбор: " + name + " — " + ex.Message);
                    }
                    finally
                    {
                        try { zapret.Disable(); } catch { }
                    }

                    result.Tested++;
                    log.Add(name + "=" + mbps.ToString("0.0"));

                    if (mbps > bestMbps)
                    {
                        bestMbps = mbps;
                        bestName = settings.Strategy;
                    }

                    try { progress(i + 1, files.Count, name, mbps); }
                    catch { }

                    Thread.Sleep(200);
                }

                if (bestName == null || bestMbps <= 0)
                {
                    Restore(settings, zapret, original, wasRunning);
                    result.Error = "Не удалось измерить скорость ни для одной стратегии.";
                    return result;
                }

                settings.Strategy = bestName;
                settings.Save();

                if (wasRunning)
                    zapret.Enable();
                else
                    zapret.Disable();

                result.Success = true;
                result.Strategy = Path.GetFileNameWithoutExtension(bestName);
                result.Mbps = bestMbps;
                Log.Info("Автоподбор: лучшая " + result.Strategy + " · " +
                    bestMbps.ToString("0.0") + " Мбит/с; " + string.Join(", ", log.ToArray()));
                return result;
            }
            catch (OperationCanceledException)
            {
                Restore(settings, zapret, original, wasRunning);
                result.Cancelled = true;
                result.Error = "Подбор остановлен.";
                return result;
            }
            catch (Exception ex)
            {
                Restore(settings, zapret, original, wasRunning);
                result.Error = ex.Message;
                return result;
            }
        }

        private static void Restore(Settings settings, ZapretManager zapret,
            string original, bool wasRunning)
        {
            try
            {
                settings.Strategy = original;
                settings.Save();

                if (wasRunning)
                    zapret.Enable();
                else
                    zapret.Disable();
            }
            catch { }
        }

        private static double Measure(CancellationToken token)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

                string url = SpeedUrl + Guid.NewGuid().ToString("N");
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Proxy = null;
                request.Timeout = 8000;
                request.ReadWriteTimeout = 8000;
                request.KeepAlive = false;
                request.UserAgent = "ApexGate/1.9.3";

                Stopwatch watch = Stopwatch.StartNew();

                using (token.Register(delegate { try { request.Abort(); } catch { } }))
                using (WebResponse response = request.GetResponse())
                using (Stream stream = response.GetResponseStream())
                {
                    byte[] buffer = new byte[64 * 1024];
                    long total = 0;

                    while (true)
                    {
                        if (token.IsCancellationRequested) return 0;

                        int read = stream.Read(buffer, 0, buffer.Length);
                        if (read <= 0) break;

                        total += read;
                        if (watch.ElapsedMilliseconds > 9000) break;
                    }

                    watch.Stop();

                    if (total < 100000 || watch.Elapsed.TotalSeconds <= 0.2)
                        return 0;

                    return total * 8.0 / watch.Elapsed.TotalSeconds / 1000000.0;
                }
            }
            catch
            {
                return 0;
            }
        }
    }
}
