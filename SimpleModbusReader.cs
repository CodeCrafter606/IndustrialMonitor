using System;
using System.Net.Sockets;

namespace IndustrialMonitorV2
{
    public static class SimpleModbusReader
    {
        public static ushort[] ReadHoldingRegisters(string ipAddress, int port, byte slaveId, ushort startAddress, ushort numberOfPoints)
        {
            using (var client = new TcpClient(ipAddress, port))
            using (var stream = client.GetStream())
            {
                byte[] request = new byte[12];
                request[0] = 0x00; request[1] = 0x01;
                request[2] = 0x00; request[3] = 0x00;
                request[4] = 0x00; request[5] = 0x06;
                request[6] = slaveId;
                request[7] = 0x03;
                request[8] = (byte)(startAddress >> 8);
                request[9] = (byte)(startAddress & 0xFF);
                request[10] = (byte)(numberOfPoints >> 8);
                request[11] = (byte)(numberOfPoints & 0xFF);

                stream.Write(request, 0, request.Length);
                stream.Flush();

                byte[] response = new byte[256];
                int bytesRead = stream.Read(response, 0, response.Length);

                if (bytesRead < 9) throw new Exception("无效的响应");

                byte[] data = new byte[numberOfPoints * 2];
                Array.Copy(response, 9, data, 0, data.Length);

                ushort[] result = new ushort[numberOfPoints];
                for (int i = 0; i < numberOfPoints; i++)
                    result[i] = (ushort)((data[i * 2] << 8) | data[i * 2 + 1]);

                return result;
            }
        }
    }
}