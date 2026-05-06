using System;
using System.Timers;
using System.IO.Ports;

namespace Synch_Sepam
{
    class Program
    {
        private static Timer _timer;

        static void Main(string[] args)
        {
            _timer = new Timer(60000);
            _timer.Elapsed += OnTimedEvent;
            _timer.AutoReset = true;

            _timer.Start();

            OnTimedEvent(null, null);

            Console.ReadLine();
            _timer.Stop();
            _timer.Dispose();
        }

        private static void OnTimedEvent(Object source, ElapsedEventArgs e)
        {
            _timer.Stop();

            try
            {
                SynchCOMSepam();
            }
            finally
            {
                _timer.Start();
            }
        }
        static void SynchCOMSepam()
        {
            string[] ports = new[]
            {
                "COM8",
                "COM12",
                "COM17",
                "COM18",
                "COM19",
                "COM20",
                "COM26",
                "COM25",
                "COM24",
                "COM23"
            };

            foreach (var port in ports)
            {
                using (SerialPort mySerialPort = new SerialPort(port))
                {
                    try
                    {
                        mySerialPort.ReadTimeout = 2000;
                        mySerialPort.WriteTimeout = 2000;

                        mySerialPort.BaudRate = 38400;
                        mySerialPort.Parity = Parity.None;
                        mySerialPort.StopBits = StopBits.One;
                        mySerialPort.DataBits = 8;
                        mySerialPort.Handshake = Handshake.None;
                        mySerialPort.RtsEnable = true;

                        mySerialPort.Open();
                        mySerialPort.Write(WriteHoldingRegisterforTime(0, 2), 0, 17);
                        mySerialPort.Close();
                    }
                    catch (TimeoutException ex)
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"[Timeout error!] {ex}");
                        Console.ResetColor();
                    }
                    catch (Exception ex)
                    {
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.WriteLine($"[Error!] {ex}");
                        Console.ResetColor();
                    }
                }
            }

            byte[] WriteHoldingRegisterforTime(int id, int startAddress)
            {
                int length = 4;

                byte[] _adr = BitConverter.GetBytes(startAddress);
                byte[] _length = BitConverter.GetBytes(length);
                byte year = (byte)(DateTime.Now.Year - 2000);
                byte day = (byte)DateTime.Now.Day;
                byte month = (byte)DateTime.Now.Month;
                byte hour = (byte)DateTime.Now.Hour;
                byte min = (byte)DateTime.Now.Minute;
                byte [] ms = BitConverter.GetBytes(DateTime.Now.Second * 1000 + DateTime.Now.Millisecond);

                byte[] data = new byte[17];

                data[0] = Convert.ToByte(id);
                data[1] = Convert.ToByte(16);
                data[2] = _adr[1];
                data[3] = _adr[0];
                data[4] = _length[1];
                data[5] = _length[0];
                data[6] = Convert.ToByte(length * 2);
                data[7] = 0;
                data[8] = year;
                data[9] = month;
                data[10] = day;
                data[11] = hour;
                data[12] = min;
                data[13] = ms[1];
                data[14] = ms[0];

                ModbusCRC(data, 15, out byte High, out byte Low);
                data[15] = Low;
                data[16] = High;

                return data;

            }

            void ModbusCRC(byte[] message, int length, out byte CRCHigh, out byte CRCLow)
            {
                ushort CRCFull = 0xFFFF;
                for (int i = 0; i < length; i++)
                {
                    CRCFull = (ushort)(CRCFull ^ message[i]);
                    for (int j = 0; j < 8; j++)
                    {
                        if ((CRCFull & 0x0001) == 0)
                            CRCFull = (ushort)(CRCFull >> 1);
                        else
                        {
                            CRCFull = (ushort)((CRCFull >> 1) ^ 0xA001);
                        }
                    }
                }
                CRCHigh = (byte)((CRCFull >> 8) & 0xFF);
                CRCLow = (byte)(CRCFull & 0xFF);
            }
        }
    }
}
