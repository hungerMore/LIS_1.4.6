using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System.IO.Ports;

namespace TsLib;

class Comm
{
    public delegate void EventHandle(byte[] readBuffer);
    public event EventHandle DataReceived;

    public System.IO.Ports.SerialPort serialPort;
    Thread thread;
    volatile bool _keepReading;

    public Comm()
    {
        serialPort = new System.IO.Ports.SerialPort();
        thread = null;
        _keepReading = false;
    }

    public bool IsOpen
    {
        get
        {
            return serialPort.IsOpen;
        }
    }

    private void StartReading()
    {
        if (!_keepReading)
        {
            _keepReading = true;
            thread = new Thread(new ThreadStart(ReadPort));
            thread.Start();
        }
    }

    public void init(string com ,int port)
    {
        try
        {
            serialPort.PortName = com;
            //波特率
            serialPort.BaudRate = port;
            //数据位
            serialPort.DataBits = 8;
            //两个停止位
            serialPort.StopBits = System.IO.Ports.StopBits.One;
            //无奇偶校验位
            serialPort.Parity = System.IO.Ports.Parity.None;
            serialPort.ReadTimeout = 100;
            serialPort.WriteTimeout = -1;
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow("扫码枪配置出错，请检查", true, LogLevel.Error);
        }  
    }

    private void StopReading()
    {
        if (_keepReading)
        {
            _keepReading = false;
            thread.Join();
            thread = null;
        }
    }

    private void ReadPort()
    {
        while (_keepReading)
        {
            if (serialPort.IsOpen)
            {
                int count = serialPort.BytesToRead;
                if (count > 0)
                {
                    byte[] readBuffer = new byte[count];
                    try
                    {
                        // TODO: do we need this?
                        //Application.DoEvents();
                        serialPort.Read(readBuffer, 0, count);
                        if (DataReceived != null)
                            DataReceived(readBuffer);
                        Thread.Sleep(100);
                    }
                    catch (TimeoutException)
                    {
                    }
                }
            }
            Thread.Sleep(1);
        }
    }

    public bool Open()
    {
        try
        {
            Close();
            serialPort.Open();
            if (serialPort.IsOpen)
            {
                StartReading();
            }
            else
            {
                LogHelper.Event_LogShow("串口打开失败！", true, LogLevel.Error);
            }
        }
        catch (Exception ex)
        {
            LogHelper.Event_LogShow("串口打开失败！", true, LogLevel.Error);
        }
        return serialPort.IsOpen;
    }

    public void Close()
    {
        StopReading();
        serialPort.Close();
    }

    public void WritePort(byte[] send, int offSet, int count)
    {
        if (IsOpen)
        {
            serialPort.Write(send, offSet, count);
        }
    }
}
