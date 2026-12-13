/*
 * AES67DSP.cs
 * 
 * This class provides methods to subscribe and unsubscribe to AES67 multicast streams on a Crestron DSP device.
 *
 * Part of the DSP1283_AES67 project, see https://github.com/garethdavisUK/Crestron_DSP1283_AES67
 *
 * (C) 2026 Gareth Davis
 * 
 * Licenced under the MIT License. See LICENSE file in the project root for full license information.
 */

using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Crestron.SimplSharp;
using Independentsoft.Exchange;
using Newtonsoft.Json.Linq;
using static Crestron.SimplSharp.CrestronZIP;
using Task = System.Threading.Tasks.Task;

namespace DSP1283_AES67
{
    public class AES67DSP
    {
        private const int DanteControlPort = 4440;
        private ushort sequenceId = 0;
        private System.Net.IPAddress dspAddress = null;
        public delegate void myDelegate(SimplSharpString data);
        public delegate void myIndexedDelegate(ushort index,SimplSharpString data);
        public myDelegate DSPStatus { get; set; }
        public myIndexedDelegate subscribedIp { get; set; }


        public void init(String controllerIP)
        {
            dspAddress= System.Net.IPAddress.Parse(controllerIP);
            DSPStatus("Init complete");
        }
        public void subscribeRTP(
            ushort rxChannel,
            String subscribeIp, ushort sourceMulticastChannel,
            ushort rtpPort)
        {
            // Increment sequence ID
            if (sequenceId < 0xFFFF) sequenceId++; else sequenceId = 0;

            // AES67 multicast stream to subscribe to
            var sourceMulticastIp = System.Net.IPAddress.Parse(subscribeIp);

            // Initialize with template
            byte[] packet = HexStringToByteArray(
                "28090070003432010000010100100000" +
                "00004202000000000000000000010000" +
                "00000068000000000000000000030040" +
                "00000000000200600000000000000000" +
                "1000000b000000000000000000402000" +
                "00000000000000000000000000000000" +
                "00010002000001000802000000000000"
            );

            // 0x04: Sequence / Transaction ID (Big-Endian)
            WriteUInt16BigEndian(packet, 0x04, sequenceId);

            // We don't have the SDP announcment, so leaving empty
            // Don't have source IP either, but it needs to be set to something for Dante Controller to display the subscription  

            // 0x44: SDP Source IPv4 (4 bytes)
            byte[] sourceIpBytes = System.Net.IPAddress.Parse("1.1.1.1").GetAddressBytes();
            Array.Copy(sourceIpBytes, 0, packet, 0x44, 4);

            // 0x4C: SDP Session ID (Big-Endian)
            //UInt32 sdpSessionId = 0;
            //WriteUInt32BigEndian(packet, 0x4C, sdpSessionId);

            // 0x60: Receiver Channel (Big-Endian)
            WriteUInt16BigEndian(packet, 0x60, rxChannel);

            // 0x66: Source Multicast channel (1 byte)
            packet[0x66] = (byte)sourceMulticastChannel;

            // 0x6A: Destination RTP UDP Port (Big-Endian)
            WriteUInt16BigEndian(packet, 0x6A, rtpPort);

            // 0x6C: Source Multicast IPv4 (4 bytes)
            byte[] multicastIpBytes = sourceMulticastIp.GetAddressBytes();
            Array.Copy(multicastIpBytes, 0, packet, 0x6C, 4);

            SendPacketAsync(packet);

        }

        public void unSubscribeRTP(ushort rxChannel)
            {
            // Increment sequence ID
            if (sequenceId < 0xFFFF) sequenceId++; else sequenceId = 0;

            // Initialize with template
            byte[] packet = HexStringToByteArray(
                "2809001C003a34100000000000000000" +
                "080020010000000300000000");


            // 0x04: Sequence / Transaction ID (Big-Endian)
            WriteUInt16BigEndian(packet, 0x04, sequenceId);


            // 0x14 - 0x15: Target Rx Channel Index (1-based, Big-Endian)
            WriteUInt16BigEndian(packet, 0x14, rxChannel);

            SendPacketAsync(packet);

        }

        public async Task SendPacketAsync(byte[] payload)
        {
            using (var udpClient = new UdpClient())
            {
                var endpoint = new System.Net.IPEndPoint(dspAddress, DanteControlPort);

                await udpClient.SendAsync(payload, payload.Length, endpoint);
                // DSPStatus($"Sent {payload.Length} bytes to {endpoint} sequence {payload[5]}");

                var receiveTask = udpClient.ReceiveAsync();
                var completedTask = await Task.WhenAny(receiveTask, Task.Delay(2000));

                if (completedTask == receiveTask)
                {
                    UdpReceiveResult response = await receiveTask;
                    decodeResponse(payload,response);
                }
                else
                {
                    DSPStatus("No response received within timeout.");
                }


            }
        }

        public void decodeResponse(byte[] payload,UdpReceiveResult response)
        {
            if (ReadUInt16BigEndian (response.Buffer,4)== ReadUInt16BigEndian(payload, 4))
            {
                //RX matches TX - check for error
                // Offset 08-09: Status / Direction (0x0001 = Reply / ACK)
                ushort status = ReadUInt16BigEndian(response.Buffer, 8);

                // Offset 10-13: 32-bit Result / Error Code (0x00000000 = Success)
                uint resultCode = ReadUInt32BigEndian(response.Buffer, 10);

                if (status == 1 )
                {
                    switch (payload[3])
                    {
                        case 0x70:
                            // Subscription
                            subscribedIp?.Invoke(ReadUInt16BigEndian(payload, 0x60), new SimplSharpString($"{payload[0x6C]}.{payload[0x6D]}.{payload[0x6E]}.{payload[0x6F]}"));
                            break;

                        case 0x1c:
                            // Unsubscription - clear the feedback IP
                            subscribedIp?.Invoke(ReadUInt16BigEndian(payload, 0x14), new SimplSharpString(""));
                            break;

                        default:
                            DSPStatus("unhandled tx rx");
                            break;
                    }
                    
                } else 
                {
                    DSPStatus($"Error: status {status} substatus {resultCode}");
                    DSPStatus($"Received {response.Buffer.Length} bytes: {ByteArrayToHexString(response.Buffer)}");
                }

            } else
            {
                DSPStatus("RX packet out of sequence");
            }//end if sequence numbers match
        }

        private static void WriteUInt16BigEndian(byte[] buffer, int offset, ushort value)
        {
            buffer[offset] = (byte)(value >> 8);
            buffer[offset + 1] = (byte)(value & 0xFF);
        }
        
        private static ushort ReadUInt16BigEndian(byte[] buffer, int offset)
        {
            return (ushort)((buffer[offset] << 8) | buffer[offset + 1]);
        }

        private static void WriteUInt32BigEndian(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)((value >> 24) & 0xFF);
            buffer[offset + 1] = (byte)((value >> 16) & 0xFF);
            buffer[offset + 2] = (byte)((value >> 8) & 0xFF);
            buffer[offset + 3] = (byte)(value & 0xFF);
        
        }
        private static uint ReadUInt32BigEndian(byte[] buffer, int offset)
        {
            return ((uint)buffer[offset] << 24) |
                   ((uint)buffer[offset + 1] << 16) |
                   ((uint)buffer[offset + 2] << 8) |
                   buffer[offset + 3];
        }

        private static byte[] HexStringToByteArray(string hex)
        {
            int length = hex.Length;
            byte[] bytes = new byte[length / 2];
            for (int i = 0; i < length; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return bytes;
        }

        private static string ByteArrayToHexString(byte[] bytes)
        {
            var sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.AppendFormat("{0:X2}", bytes[i]);
            }
            return sb.ToString();
        }


    }
}
