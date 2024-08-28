using System.Text;

namespace codecrafters_dns_server;

public class DnsHeader : DnsQuestion
{
    private readonly byte[] _udpPacket;

    protected DnsHeader(byte[] header)
    {
        if (header.Length == 0)
        {
            throw new ArgumentException();
        }
        
        _udpPacket = header;
        InitializeHeaderValues();
    }

    public string DomainName => GetDomainName(_udpPacket);

    public void SetPacketIdentifier(ushort packetIdentifier)
    {
        PacketIdentifier = packetIdentifier;
    }

    public ushort PacketIdentifier
    {
        get => (ushort)((_udpPacket[0] << 8) | _udpPacket[1]);
        private set
        {
            _udpPacket[0] = (byte)(value >> 8);
            _udpPacket[1] = (byte)(value & 0xFF);
        }
    }

    private bool IsQuery { get; set; }
    private int OpCode { get; set; }
    private bool AuthoritativeAnswer { get; set; }
    private bool Truncation { get; set; }
    private bool RecursionDesired { get; set; }
    private bool RecursionAvailable { get; set; }
    private int ResponseCode { get; set; }

    private int QuestionCount
    {
        get => DnsQuestions.Count;
        set
        {
            _udpPacket[4] = (byte)(value >> 8);
            _udpPacket[5] = (byte)(value & 0xFF);
        }
    }

    private int AnswerRecordCount
    {
        get => DnsAnswers.Count;
        set
        {
            _udpPacket[6] = (byte)(value >> 8);
            _udpPacket[7] = (byte)(value & 0xFF);
        }
    }
    
    private int AuthorityRecordCount { get; set; }
    private int AdditionalRecordCount { get; set; }

    protected byte[] GetHeaderBytes()
    {
        var headerBytes = new byte[12];

        headerBytes[0] = (byte)(PacketIdentifier >> 8);
        headerBytes[1] = (byte)(PacketIdentifier & 0xFF);

        IsQuery = false;

        headerBytes[2] = (byte)((IsQuery ? 0 : 1) << 7 | (OpCode & 0xF) << 3 |
                             (AuthoritativeAnswer ? 1 : 0) << 2 |
                             (Truncation ? 1 : 0) << 1 | (RecursionDesired ? 1 : 0));
        headerBytes[3] =
            (byte)((RecursionAvailable ? 1 : 0) << 7 | (ResponseCode & 0xF));

        headerBytes[4] = (byte)(QuestionCount >> 8);
        headerBytes[5] = (byte)(QuestionCount & 0xFF);
        headerBytes[6] = (byte)(AnswerRecordCount >> 8);
        headerBytes[7] = (byte)(AnswerRecordCount & 0xFF);
        headerBytes[8] = (byte)(AuthorityRecordCount >> 8);
        headerBytes[9] = (byte)(AuthorityRecordCount & 0xFF);
        headerBytes[10] = (byte)(AdditionalRecordCount >> 8);
        headerBytes[11] = (byte)(AdditionalRecordCount & 0xFF);

        var dnsQuestionBytes = GetDnsQuestionBytes();
        var dnsAnswerBytes = GetDnsAnswerBytes();
        
        var totalSize = headerBytes.Length + dnsQuestionBytes.Length + dnsAnswerBytes.Length;
        var totalBytes = new byte[totalSize];
        
        Array.Copy(headerBytes, 0, totalBytes, 0, headerBytes.Length);
        Array.Copy(dnsQuestionBytes, 0, totalBytes, headerBytes.Length, dnsQuestionBytes.Length);
        Array.Copy(dnsAnswerBytes, 0, totalBytes, headerBytes.Length + dnsQuestionBytes.Length, dnsAnswerBytes.Length);

        return totalBytes;
    }

    public sealed override string ToString()
    {
        return $"DnsHeader:\n" +
               $"  Id: {PacketIdentifier}\n" +
               $"  IsQuery: {IsQuery}\n" +
               $"  OpCode: {OpCode}\n" +
               $"  AuthoritativeAnswer: {AuthoritativeAnswer}\n" +
               $"  Truncation: {Truncation}\n" +
               $"  RecursionDesired: {RecursionDesired}\n" +
               $"  RecursionAvailable: {RecursionAvailable}\n" +
               $"  ResponseCode: {ResponseCode}\n" +
               $"  QuestionCount: {QuestionCount}\n" +
               $"  AnswerRecordCount: {AnswerRecordCount}\n" +
               $"  AuthorityRecordCount: {AuthorityRecordCount}\n" +
               $"  AdditionalRecordCount: {AdditionalRecordCount}";
    }
    
    private void InitializeHeaderValues()
    {
        IsQuery = (_udpPacket[2] & 0x80) == 0;
        OpCode = (_udpPacket[2] >> 3) & 0xF;
        AuthoritativeAnswer = (_udpPacket[2] & 0x4) == 1;
        Truncation = (_udpPacket[2] & 0x2) == 1;
        RecursionDesired = (_udpPacket[2] & 0x1) == 1;
        RecursionAvailable = (_udpPacket[3] & 0x80) == 1;
        // ResponseCode = _udpPacket[3] & 0xF;
        ResponseCode = OpCode == 0 ? 0 : 4;
        QuestionCount = (ushort)((_udpPacket[4] << 8) | _udpPacket[5]);
        AnswerRecordCount = (ushort)((_udpPacket[6] << 8) | _udpPacket[7]);
        AuthorityRecordCount = (ushort)((_udpPacket[8] << 8) | _udpPacket[9]);
        AdditionalRecordCount = (ushort)((_udpPacket[10] << 8) | _udpPacket[11]);
    }

    private string GetDomainName(byte[] udpPacket)
    {
        var labels = new List<string>();
        var startIndex = 12;

        while (true)
        {
            if (udpPacket[startIndex] == 0)
            {
                break;
            }

            int length = udpPacket[startIndex];
            var labelStartIndex = startIndex + 1;
            labels.Add(Encoding.ASCII.GetString(udpPacket, labelStartIndex, length));
            startIndex = labelStartIndex + length;
        }

        var domainName = string.Join(".", labels);
        return domainName;
    }
}