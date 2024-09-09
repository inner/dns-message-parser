using System.Net;
using System.Net.Sockets;
using codecrafters_dns_server;

// dig @127.0.0.1 -p 2053 +noedns jetfit.net

var programArgs = args
    .Select(x => x.Replace("\"", string.Empty))
    .ToArray();

var resolverAddressString = Array.IndexOf(programArgs, "--resolver") != -1
    ? programArgs[Array.IndexOf(programArgs, "--resolver") + 1]
    : null;

UdpClient forwarder = null!;
IPEndPoint forwarderEndpoint = null!;

var forwardingEnabled = !string.IsNullOrWhiteSpace(resolverAddressString);
if (forwardingEnabled)
{
    var resolverAddressStringParts = resolverAddressString!.Split(':');
    var resolverAddress = IPAddress.Parse(resolverAddressStringParts[0]);
    var resolverPort = int.Parse(resolverAddressStringParts[1]);
    forwarderEndpoint = new IPEndPoint(resolverAddress, resolverPort);
    forwarder = new UdpClient();
}

var ipAddress = IPAddress.Parse("127.0.0.1");
var port = 2053;
var udpEndPoint = new IPEndPoint(ipAddress, port);
var udpClient = new UdpClient(udpEndPoint);

while (true)
{
    var sourceEndPoint = new IPEndPoint(IPAddress.Any, 0);
    var sourceData = udpClient.Receive(ref sourceEndPoint);
    var sourceDnsMessage = new DnsMessage(sourceData);

    if (forwardingEnabled)
    {
        Console.WriteLine("Forwarding enabled");

        if (sourceDnsMessage.QuestionCount == 1)
        {
            sourceDnsMessage.QueryResponse = true;

            await forwarder.SendAsync(
                sourceDnsMessage.GetBytes(),
                sourceDnsMessage.GetBytes().Length,
                forwarderEndpoint);

            var resolverResponseData = await forwarder.ReceiveAsync();

            udpClient.Send(
                resolverResponseData.Buffer,
                resolverResponseData.Buffer.Length,
                sourceEndPoint);

            Console.WriteLine(new DnsMessage(resolverResponseData.Buffer));
        }
        else
        {
            var dnsQueryResults = new List<UdpReceiveResult>();
            foreach (var dnsQuestionItem in sourceDnsMessage.DnsQuestions)
            {
                var queryDnsMessage = new DnsMessage(sourceData)
                {
                    QueryResponse = true
                };

                queryDnsMessage.AddDnsQuestion(
                    new DnsQuestionItem(dnsQuestionItem.DomainName, DnsType.A, DnsClass.In));

                await forwarder.SendAsync(
                    queryDnsMessage.GetBytes(),
                    queryDnsMessage.GetBytes().Length,
                    forwarderEndpoint);

                var resolverResponseData = await forwarder.ReceiveAsync();
                dnsQueryResults.Add(resolverResponseData);
            }

            foreach (var resolverResponseDnsMessage in dnsQueryResults
                         .Select(dnsQueryResult => new DnsMessage(dnsQueryResult.Buffer)))
            {
                var dnsAnswerItems = resolverResponseDnsMessage.DnsAnswers.ToList();
                if (dnsAnswerItems.Count > 0)
                {
                    foreach (var dnsAnswerItem in dnsAnswerItems)
                    {
                        resolverResponseDnsMessage.AddDnsAnswer(dnsAnswerItem);
                    }
                }
                else
                {
                    // Hardcode some DNS answers for testing purposes
                    resolverResponseDnsMessage.AddDnsAnswer(
                        new DnsAnswerItem("jetfit.net", DnsType.A, DnsClass.In, 60, "8.8.8.8"));
                    resolverResponseDnsMessage.AddDnsAnswer(
                        new DnsAnswerItem("google.com", DnsType.A, DnsClass.In, 60, "8.8.8.8"));
                }

                resolverResponseDnsMessage.QueryResponse = false;

                udpClient.Send(
                    resolverResponseDnsMessage.GetBytes(),
                    resolverResponseDnsMessage.GetBytes().Length,
                    sourceEndPoint);

                Console.WriteLine(resolverResponseDnsMessage);
            }
        }
    }
    else
    {
        // It will only be a single DNS Question in this case
        var dnsQuestions = sourceDnsMessage.DnsQuestions.ToList();

        foreach (var dnsQuestionItem in dnsQuestions)
        {
            sourceDnsMessage.AddDnsAnswer(
                new DnsAnswerItem(dnsQuestionItem.DomainName, DnsType.A, DnsClass.In, 60, "8.8.8.8"));
        }

        udpClient.Send(
            sourceDnsMessage.GetBytes(),
            sourceDnsMessage.GetBytes().Length,
            sourceEndPoint);

        Console.WriteLine(sourceDnsMessage);
    }
}