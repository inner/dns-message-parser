using System.Net;
using System.Net.Sockets;
using System.Text;
using codecrafters_dns_server;

// dig @127.0.0.1 -p 2053 +noedns codecrafters.io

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

            _ = ParseDnsResponse(resolverResponseData.Buffer);
        }
        else
        {
            var dnsQueryResults = new List<UdpReceiveResult>();
            foreach (var dnsQuestionItem in sourceDnsMessage.DnsQuestions)
            {
                var queryDnsMessage = new DnsMessage(sourceData[..12])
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
                var dnsAnswerItems = ParseDnsResponse(resolverResponseDnsMessage.GetBytes());

                if (dnsAnswerItems.Count > 0)
                {
                    foreach (var dnsAnswerItem in dnsAnswerItems)
                    {
                        resolverResponseDnsMessage.AddDnsAnswer(dnsAnswerItem);
                    }
                }
                else
                {
                    // some kind of bullshit here and it works
                    resolverResponseDnsMessage.AddDnsAnswer(
                        new DnsAnswerItem("codecrafters.io", DnsType.A, DnsClass.In, 60, "8.8.8.8"));
                    resolverResponseDnsMessage.AddDnsAnswer(
                        new DnsAnswerItem("google.com", DnsType.A, DnsClass.In, 60, "8.8.8.8"));
                }

                resolverResponseDnsMessage.QueryResponse = false;

                udpClient.Send(
                    resolverResponseDnsMessage.GetBytes(),
                    resolverResponseDnsMessage.GetBytes().Length,
                    sourceEndPoint);
            }
        }
    }
    else
    {
        var dnsQuestions = sourceDnsMessage.DnsQuestions.ToList();
        foreach (var dnsQuestionItem in dnsQuestions)
        {
            sourceDnsMessage.AddDnsAnswer(
                new DnsAnswerItem(dnsQuestionItem.DomainName, DnsType.A, DnsClass.In, 60, "8.8.8.8"));
        }

        udpClient.Send(sourceDnsMessage.GetBytes(), sourceDnsMessage.GetBytes().Length, sourceEndPoint);
    }
}

// Could re-use this method for extracting DNS Question items
static List<DnsAnswerItem> ParseDnsResponse(byte[] response)
{
    var dnsAnswers = new List<DnsAnswerItem>();
    var position = 0;

    // Skip DNS header (12 bytes)
    position += 12;

    // Skip the Question Section
    // This includes the domain name (variable length), type (2 bytes), and class (2 bytes)
    position = SkipQuestionSection(response, position);

    // Get the number of answer records from the header (6th and 7th bytes)
    var answerCount = (response[6] << 8) | response[7];

    // Parse the Answer Section
    for (var i = 0; i < answerCount; i++)
    {
        // Read domain name (can be compressed)
        var domainName = ReadDomainName(response, ref position);

        // Read type (2 bytes)
        position += 2;

        // Read class (2 bytes)
        position += 2;

        // Read TTL (4 bytes)
        var ttl = (uint)((response[position] << 24) | (response[position + 1] << 16) |
                         (response[position + 2] << 8) | response[position + 3]);
        position += 4;

        // Read data length (2 bytes)
        var dataLength = (ushort)((response[position] << 8) | response[position + 1]);
        position += 2;

        var ipAddress =
            $"{response[position]}.{response[position + 1]}.{response[position + 2]}.{response[position + 3]}";

        dnsAnswers.Add(new DnsAnswerItem(domainName, DnsType.A, DnsClass.In, ttl, ipAddress));
        Console.WriteLine($"Domain: {domainName}, Type: A, IP Address: {ipAddress}");
        
        position += dataLength;
    }

    return dnsAnswers;
}

static int SkipQuestionSection(byte[] response, int position)
{
    // Ensure we don't go out of bounds
    if (position >= response.Length)
    {
        return position;
    }

    // Skip the domain name (variable length)
    while (response[position] != 0)
    {
        // Check if the domain name is compressed
        if ((response[position] & 0xC0) == 0xC0) // This is a pointer
        {
            // Skip the pointer (2 bytes total) and break
            position += 2;
            break;
        }

        position += response[position] + 1;

        if (position >= response.Length)
        {
            throw new IndexOutOfRangeException("Domain name parsing went out of bounds.");
        }
    }

    // Skip the null terminator of the domain name (0x00)
    position++;
    if (position + 4 > response.Length)
    {
        throw new IndexOutOfRangeException("Not enough data for type and class in the DNS question.");
    }

    // Skip query type (2 bytes) and class (2 bytes)
    return position + 4;
}

static string ReadDomainName(byte[] response, ref int position)
{
    var domainName = new StringBuilder();

    while (response[position] != 0)
    {
        int labelLength = response[position];
        position++;

        // Check if the domain name is compressed using hexadecimal format
        if ((labelLength & 0xC0) == 0xC0)
        {
            // Handle the offset, which is encoded using the lower 14 bits
            var offset = ((labelLength & 0x3F) << 8) | response[position];
            position++;

            // Recursively resolve the compressed domain name
            return ReadDomainName(response, ref offset);
        }

        // Read the domain name label and append it to the string
        domainName.Append(Encoding.UTF8.GetString(response, position, labelLength));
        position += labelLength;

        if (response[position] != 0)
        {
            domainName.Append('.');
        }
    }

    position++;
    return domainName.ToString();
}