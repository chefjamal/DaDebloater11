using DaDebloater11;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace LabProbe;

// Answers the one release question of the app on this machine only, so an update can be tested before anything is published.
internal static class FakeRelease
{
    internal const string Offered="1.0.0";
    static readonly Uri Asked=new(ReleaseCheck.Endpoint);
    internal static string Host => Asked.Host;
    internal static byte[] Answer => JsonSerializer.SerializeToUtf8Bytes(new { tag_name="v"+Offered,draft=false,html_url=ReleaseCheck.Releases+"/tag/v"+Offered });

    internal static X509Certificate2 Certificate()
    {
        using var rsa=RSA.Create(2048);
        var request=new CertificateRequest("CN="+Host,rsa,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var names=new SubjectAlternativeNameBuilder();
        names.AddDnsName(Host);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid("1.3.6.1.5.5.7.3.1")],false));
        // Wide dates, because a tested option moves the guest clock by hours.
        using var made=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-3),DateTimeOffset.UtcNow.AddDays(3));
        return X509CertificateLoader.LoadPkcs12(made.Export(X509ContentType.Pfx),null);
    }

    // Counts only the exact request of the app. Everything else gets 404.
    internal static void Serve(TcpListener listener,X509Certificate2 certificate,Func<bool> stop,Action served)
    {
        while(!stop())
        {
            if(!listener.Pending()) { Thread.Sleep(100); continue; }
            try
            {
                using var client=listener.AcceptTcpClient();
                client.ReceiveTimeout=client.SendTimeout=10000;
                using var stream=new SslStream(client.GetStream());
                stream.AuthenticateAsServer(certificate);
                var head=new StringBuilder();
                var part=new byte[2048];
                while(head.Length<16384 && !head.ToString().Contains("\r\n\r\n",StringComparison.Ordinal))
                {
                    int read=stream.Read(part);
                    if(read==0) break;
                    head.Append(Encoding.ASCII.GetString(part,0,read));
                }
                bool right=head.ToString().StartsWith($"GET {Asked.AbsolutePath} HTTP/1.1\r\n",StringComparison.Ordinal);
                var body=right ? Answer : [];
                stream.Write(Encoding.ASCII.GetBytes($"HTTP/1.1 {(right ? "200 OK" : "404 Not Found")}\r\nContent-Type: application/json\r\nContent-Length: {body.Length}\r\nConnection: close\r\n\r\n"));
                stream.Write(body);
                stream.Flush();
                if(right) served();
            }
            catch(Exception ex) when(ex is IOException or SocketException or AuthenticationException) { }
        }
    }
}
