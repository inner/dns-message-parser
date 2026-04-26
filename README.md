# DNS Message Parser

A small C# networking project that works directly with DNS packets over UDP.

The project focuses on low-level protocol work rather than application-level
frameworks: reading bytes from UDP datagrams, decoding DNS headers and question
sections, handling domain-name labels and compression pointers, and serializing
responses back into wire-format packets.

It was originally built as part of hands-on systems programming practice with
Codecrafters. I use it as a compact example of my interest in networking,
binary protocols, and the mechanics underneath everyday developer tools.

## What It Currently Does

- Listens for UDP packets on port `2053`
- Parses DNS headers, question sections, and A-record answers
- Reads DNS domain names from their length-prefixed wire format
- Handles compressed domain-name pointers when reading response packets
- Serializes DNS headers, questions, and A-record answers back to bytes
- Returns simple A-record responses for incoming questions
- Can forward queries to an upstream resolver with `--resolver host:port`
- Logs decoded packet details so the request/response shape is visible while
  experimenting

## Design Notes

The code deliberately stays close to the protocol:

- `UdpClient` is used directly instead of a web framework or RPC abstraction
- packet fields are decoded with byte offsets, masks, and network byte order
- DNS questions and answers are represented as small records after parsing
- response bytes are assembled explicitly before being sent back to the client

That directness is the point of the project. It makes the DNS packet format
traceable from the raw datagram to the parsed structures and back to the wire.

## Scope And Limitations

This is a learning-oriented protocol implementation, not a production resolver.

The current implementation is intentionally narrow:

- A records are the practical focus
- unsupported record types are not handled comprehensively
- recursive resolution is delegated to an upstream resolver when forwarding is
  enabled
- validation and error handling are minimal
- there is no caching, zone storage, TCP fallback, DNSSEC, EDNS support, or full
  RFC coverage

The examples below stick to the behavior that is currently implemented.

## Running With Docker

Prerequisites:

- Docker

Create a Docker network:

```console
$ docker network create dns-message-parser-net
```

Start the project in a .NET SDK container:

```console
$ docker run --rm \
  --name dns-message-parser \
  --network dns-message-parser-net \
  -p 2053:2053/udp \
  -v "$PWD:/app" \
  -w /app \
  mcr.microsoft.com/dotnet/sdk:8.0 \
  dotnet run --project dns-message-parser.csproj
```

The process listens on UDP port `2053`.

## Querying With `dig`

If you have `dig` installed locally:

```console
$ dig @127.0.0.1 -p 2053 example.com A +noedns +short
8.8.8.8

$ dig @127.0.0.1 -p 2053 jetfit.net A +noedns +noall +answer
jetfit.net.		60	IN	A	8.8.8.8
```

## Forwarding To An Upstream Resolver

Start the project with an upstream resolver:

```console
$ docker run --rm \
  --name dns-message-parser \
  --network dns-message-parser-net \
  -p 2053:2053/udp \
  -v "$PWD:/app" \
  -w /app \
  mcr.microsoft.com/dotnet/sdk:8.0 \
  dotnet run --project dns-message-parser.csproj -- --resolver 8.8.8.8:53
```

Then query it the same way:

```console
$ docker run --rm --network dns-message-parser-net alpine:3.20 sh -lc \
  "apk add --no-cache bind-tools >/dev/null && dig @dns-message-parser -p 2053 example.com A +noedns +short"
```

In this mode, the project forwards the query to the configured resolver and
returns the resolver response to the client.

## Repository Structure

- [src/Server.cs](src/Server.cs) wires UDP receive/send behavior and optional
  forwarding
- [src/DnsMessage.cs](src/DnsMessage.cs) combines header, question, and answer
  parsing into a packet-level model
- [src/DnsHeader.cs](src/DnsHeader.cs) decodes and serializes DNS header fields
- [src/DnsQuestion.cs](src/DnsQuestion.cs) parses DNS question records
- [src/DnsAnswer.cs](src/DnsAnswer.cs) parses A-record response data
- [src/Extensions.cs](src/Extensions.cs) contains wire-format helpers for domain
  names, questions, and answers
- [src/Enums.cs](src/Enums.cs) defines the currently supported DNS type and class
  values

## Authorship And AI Usage

The implementation in this repository was written by me as part of practical
networking and systems programming study.

AI tools were used in a supporting role for documentation and review, closer to
an interactive reference than a source of the core implementation.

## What I Would Improve Next

If I continue developing this project, the next areas I would focus on are:

- clearer separation between packet parsing, response construction, and network
  I/O
- stronger validation for malformed packets
- tests with captured DNS packets and known-good byte sequences
- broader record-type support beyond A records
- more accurate forwarding behavior for multi-question packets
- container packaging with a small runtime image instead of running from the SDK
  image
