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

    var receivedDnsMessage = new DnsMessage(receivedData);

    var dnsMessage = new DnsMessage(receivedData);
    
    dnsMessage.SetPacketIdentifier(receivedDnsMessage.PacketIdentifier);
    
    foreach (var dnsQuestionItem in receivedDnsMessage.DnsQuestions)
    {
        dnsMessage.AddDnsQuestion(new DnsQuestionItem(dnsQuestionItem.DomainName, DnsType.A, DnsClass.In));
        dnsMessage.AddDnsAnswer(new DnsAnswerItem(dnsQuestionItem.DomainName, DnsType.A, DnsClass.In, 60, "8.8.8.8"));
    }
    
    udpClient.Send(dnsMessage.GetBytes(), dnsMessage.GetBytes().Length, sourceEndPoint);
}