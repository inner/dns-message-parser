namespace codecrafters_dns_server;

public enum DnsType
{
    A = 1,
    Ns = 2,
    Md = 3,
    Mf = 4,
    Cname = 5,
    Soa = 6,
    Mb = 7,
    Mg = 8,
    Mr = 9,
    Null = 10,
    Wks = 11,
    Ptr = 12,
    Hinfo = 13,
    Minfo = 14,
    Mx = 15,
    Txt = 16
}

public enum DnsClass
{
    In = 1,
    Cs = 2,
    Ch = 3,
    Hs = 4
}