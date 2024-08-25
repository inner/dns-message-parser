using System.Net;
using System.Net.Sockets;
using codecrafters_dns_server;

var ipAddress = IPAddress.Parse("127.0.0.1");
var port = 2053;
var udpEndPoint = new IPEndPoint(ipAddress, port);

var udpClient = new UdpClient(udpEndPoint);

while (true)
{
    var sourceEndPoint = new IPEndPoint(IPAddress.Any, 0);
    var receivedData = udpClient.Receive(ref sourceEndPoint);
    var dnsMessage = new DnsMessage(receivedData);
    Console.WriteLine(dnsMessage.DnsHeader);
    Console.WriteLine(dnsMessage.DnsQuestion);

    var response = dnsMessage.DnsHeader.GetHeaderResponse();
    udpClient.Send(response, response.Length, sourceEndPoint);
}