using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net.Sockets;
using System.Net;
using System.Drawing;
using System.Threading.Tasks;
using System.Threading;
using Newtonsoft.Json;
using Utils;

namespace UtilNetwork
{
    public class SocketServer
    {
        Func<string, IPAddress, Result> Action;
        /// <summary>
        /// Білий список: IP або IPv4 CIDR ("10.1.5.20", "10.1.5.0/24"), "*" - всі. Читається при кожному підключенні. null - перевірка вимкнена (стара поведінка).
        /// </summary>
        IEnumerable<string> GetAllowedIP;
        bool IsStart = false;
        Socket listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint ipPoint = new IPEndPoint(IPAddress.Any, 3443);//(IPAddress.Parse(IP), IpPort);
        int SizeBuffer;
        public SocketServer(int pPort, Func<string, Result> pS, int pSizeBuffer = 1024) : this(pPort, (pData, pIP) => pS(pData), null, pSizeBuffer) { }

        /// <summary>
        /// pS - обробник (дані, IP відправника);
        /// pGetAllowedIP - білий список (IP / CIDR / "*"), читається при кожному підключенні; null - без перевірки. Localhost дозволено завжди.
        /// </summary>
        public SocketServer(int pPort, Func<string, IPAddress, Result> pS, IEnumerable<string> pGetAllowedIP, int pSizeBuffer = 1024)
        {
            Action = pS;
            GetAllowedIP = pGetAllowedIP;
            ipPoint = new IPEndPoint(IPAddress.Any, pPort);
            SizeBuffer = pSizeBuffer;
            FileLogger.WriteLogMessage(this, "SocketServer", $"Port=>{pPort} IsCheckIP=>{GetAllowedIP != null}", eTypeLog.Error);
        }

        /// <summary>
        /// Чи дозволено IP звертатись до сервера: localhost, pGetAllowedIP (IP / CIDR / "*").
        /// </summary>
        public bool IsAllowedIP(IPAddress pIP)
        {
            if (GetAllowedIP == null) return true;
            if (pIP == null) return false;
            if (pIP.IsIPv4MappedToIPv6) pIP = pIP.MapToIPv4();
            if (IPAddress.IsLoopback(pIP)) return true;
            try
            {
                return GetAllowedIP?.Any(el => el?.Trim() == "*" || IsIPInRange(pIP, el)) == true;
            }
            catch (Exception e) { FileLogger.WriteLogMessage(this, nameof(IsAllowedIP), e); }
            return false;
        }

        /// <summary>
        /// Порівняння IP з "10.1.5.20" або підмережею "10.1.5.0/24" (CIDR лише для IPv4).
        /// </summary>
        public static bool IsIPInRange(IPAddress pIP, string pRange)
        {
            if (pIP == null || string.IsNullOrWhiteSpace(pRange)) return false;
            if (pIP.IsIPv4MappedToIPv6) pIP = pIP.MapToIPv4();
            var Parts = pRange.Trim().Split('/');
            if (!IPAddress.TryParse(Parts[0], out var Net)) return false;
            if (Net.IsIPv4MappedToIPv6) Net = Net.MapToIPv4();
            if (Parts.Length == 1) return pIP.Equals(Net);
            if (Parts.Length != 2 || !int.TryParse(Parts[1], out int Bits) || Bits < 0 || Bits > 32) return false;
            if (pIP.AddressFamily != AddressFamily.InterNetwork || Net.AddressFamily != AddressFamily.InterNetwork) return false;
            uint Mask = Bits == 0 ? 0u : uint.MaxValue << (32 - Bits);
            uint Ip = BitConverter.ToUInt32(pIP.GetAddressBytes().Reverse().ToArray(), 0);
            uint N = BitConverter.ToUInt32(Net.GetAddressBytes().Reverse().ToArray(), 0);
            return (Ip & Mask) == (N & Mask);
        }

        //public async Task StartAsync()
        //{
        //    try
        //    {
        //        FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, "Start Socket");
        //        // связываем сокет с локальной точкой, по которой будем принимать данные
        //        listenSocket.Bind(ipPoint);

        //        // начинаем прослушивание
        //        listenSocket.Listen(10);
        //        //Console.WriteLine("Сервер запущен. Ожидание подключений...");

        //        IsStart = true;
        //        while (IsStart)
        //        {
        //            Socket handler = await listenSocket.AcceptAsync();
        //            FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, "Connect Socket");
        //            //Console.WriteLine("Connect");
        //            try
        //            {
        //                // получаем сообщение
        //                StringBuilder builder = new StringBuilder();
        //                int bytes = 0; // количество полученных байтов
        //                byte[] data = new byte[SizeBuffer]; // буфер для получаемых данных

        //                do
        //                {
        //                    bytes = await handler.ReceiveAsync(data, SocketFlags.None);
        //                    builder.Append(Encoding.UTF8.GetString(data, 0, bytes)); //!!!! в цілому неправильне місце для конвертації в string. Вирішуємо за рахунок великого буфера.
        //                    Console.WriteLine(builder.ToString());
        //                }
        //                while (handler.Available > 0);

        //                var res = Action(builder.ToString());//
        //                //Console.WriteLine(DateTime.Now.ToShortTimeString() + ": " + builder.ToString());

        //                data = Encoding.UTF8.GetBytes(res.ToJSON());

        //                //Console.WriteLine("Відправляємо відповідь");
        //                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, $"Socket Відправляємо відповідь {res}");
        //                await handler.SendAsync(data, SocketFlags.None);
        //            }
        //            catch (Exception ex) {
        //                try
        //                {
        //                    Status res= new Status(ex);
        //                    var data = Encoding.UTF8.GetBytes(res.ToJSON());
        //                    await handler.SendAsync(data, SocketFlags.None);
        //                }
        //                catch (Exception) { };
        //                FileLogger.WriteLogMessage(this, "StartAsync", ex);
        //            }
        //            finally
        //            {
        //                // закрываем сокет
        //                FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, $"Socket Close");
        //                handler.Shutdown(SocketShutdown.Both);
        //                handler.Close();
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        FileLogger.WriteLogMessage(this, System.Reflection.MethodBase.GetCurrentMethod().Name, $"Socket {ex.Message}");
        //        //Console.WriteLine(ex.Message);
        //    }           
        //}
        public async Task StartAsync()
        {
            try
            {
                FileLogger.WriteLogMessage(this, nameof(StartAsync), "Start Socket");

                listenSocket.Bind(ipPoint);
                listenSocket.Listen(10);

                IsStart = true;

                while (IsStart)
                {
                    Socket handler = await listenSocket.AcceptAsync();

                    _ = Task.Run(async () =>
                    {
                        IPAddress RemoteIP = null;
                        try
                        {
                            RemoteIP = (handler.RemoteEndPoint as IPEndPoint)?.Address;
                            if (RemoteIP?.IsIPv4MappedToIPv6 == true)
                                RemoteIP = RemoteIP.MapToIPv4();
                            FileLogger.WriteLogMessage(this, nameof(StartAsync), $"Connect Socket IP=>{RemoteIP}");

                            if (!IsAllowedIP(RemoteIP))
                            {
                                // Чужий IP: нічого не читаємо і не відповідаємо, лише фіксуємо спробу.
                                FileLogger.WriteLogMessage(this, nameof(StartAsync), $"Socket відхилено з'єднання з IP=>{RemoteIP} (немає в білому списку)", eTypeLog.Error);
                                return;
                            }

                            StringBuilder builder = new StringBuilder();
                            int bytes = 0;
                            byte[] data = new byte[SizeBuffer];

                            do
                            {
                                bytes = await handler.ReceiveAsync(data, SocketFlags.None);
                                builder.Append(Encoding.UTF8.GetString(data, 0, bytes));
                                Console.WriteLine(builder.ToString());
                            }
                            while (handler.Available > 0);

                            var res = Action(builder.ToString(), RemoteIP);

                            data = Encoding.UTF8.GetBytes(res.ToJSON());
                            FileLogger.WriteLogMessage(this, nameof(StartAsync), $"Socket Відправляємо відповідь {res.ToJSON()}");

                            await handler.SendAsync(data, SocketFlags.None);
                        }
                        catch (Exception ex)
                        {
                            try
                            {
                                Result res = new Result(ex);
                                var data = Encoding.UTF8.GetBytes(res.ToJSON());
                                await handler.SendAsync(data, SocketFlags.None);
                            }
                            catch(Exception exx)
                            {
                                FileLogger.WriteLogMessage(this, nameof(StartAsync), exx);
                            }

                            FileLogger.WriteLogMessage(this, nameof(StartAsync), ex);
                        }
                        finally
                        {
                            FileLogger.WriteLogMessage(this, nameof(StartAsync), "Socket Close");

                            try { handler.Shutdown(SocketShutdown.Both); } catch { }
                            handler.Close();
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                FileLogger.WriteLogMessage(this, nameof(StartAsync), $"Socket {ex.Message}");
            }
        }
        public void Stop()
        {
            IsStart = false;
        }
    }

    public class SocketClient
    {
        Socket client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        IPEndPoint ipEndPoint = new IPEndPoint(IPAddress.Any, 3443);//(IPAddress.Parse(IP), IpPort);

        public SocketClient(IPAddress pIP, int pPort)
        {
            ipEndPoint = new IPEndPoint(pIP, pPort);
        }

        public async Task<Result> StartAsync(string pData,int pTimeoutConnect=2000)
        {
            Result res = null;
            using var cts = new CancellationTokenSource(pTimeoutConnect);
         
            try
            {
                await client.ConnectAsync(ipEndPoint, cts.Token);
                var messageBytes = Encoding.UTF8.GetBytes(pData);
                var aa = await client.SendAsync(messageBytes, SocketFlags.None);

                // Receive ack.
                var buffer = new byte[10000];

                var received = client.ReceiveAsync(buffer, SocketFlags.None);
                received.Wait(5000);
                if (received.IsCompleted)
                {
                    var r = Encoding.UTF8.GetString(buffer, 0, received.Result);
                    res = JsonConvert.DeserializeObject<Result>(r);
                }
                else
                { res = new(-1, "TimeOut"); }
            }
            catch (Exception ex)
            {
                res = new(ex);
            }
            finally
            {
                client.Shutdown(SocketShutdown.Both);
            }
            return res;
        }

        public async Task<Result<D>> StartAsync<D>(string pData, bool IsResultStatus = true)
        {
            Result<D> res = null;
            try
            {
                await client.ConnectAsync(ipEndPoint);
                var messageBytes = Encoding.UTF8.GetBytes(pData);
                var aa = await client.SendAsync(messageBytes, SocketFlags.None);

                // Receive ack.
                var buffer = new byte[10000];

                var received = client.ReceiveAsync(buffer, SocketFlags.None);
                //received.Wait(5000);
                if (received.IsCompleted)
                {
                    var r = Encoding.UTF8.GetString(buffer, 0, received.Result);
                    if (IsResultStatus)
                        res = JsonConvert.DeserializeObject<Result<D>>(r);
                    else
                        res = new() { Data = JsonConvert.DeserializeObject<D>(r) };
                }
                else
                { res = new(-1, "TimeOut"); }
            }
            catch (Exception ex)
            {
                res = new(ex);
            }
            finally
            {
                client.Shutdown(SocketShutdown.Both);
            }
            return res;
        }

        public async Task<(Result, byte[])> StartAsyn(byte[] pData)
        {
            Result res = null;
            // Receive ack.
            var buffer = new byte[10000];
            try
            {
                await client.ConnectAsync(ipEndPoint);
                //var messageBytes = Encoding.UTF8.GetBytes(pData);
                var aa = await client.SendAsync(pData, SocketFlags.None);

                var received = client.ReceiveAsync(buffer, SocketFlags.None);

                if (received.IsCompleted)
                {
                    var r = Encoding.UTF8.GetString(buffer, 0, received.Result);
                    res = JsonConvert.DeserializeObject<Result>(r);
                }
                else
                { res = new(-1, "TimeOut"); }
            }
            catch (Exception ex)
            {
                res = new(ex);
            }
            finally
            {
                client.Shutdown(SocketShutdown.Both);
            }
            return (res, buffer);
        }

    }
}
