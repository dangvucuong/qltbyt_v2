using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using iText.Kernel.Pdf;
using iText.Signatures;
using Org.BouncyCastle.Math;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.Utilities.Collections;
using Org.BouncyCastle.X509;
using QLTBYT.API.Helpers;

namespace QLTBYT.API.Tests.Phase3;

public class RemoteSignedPdfTests
{
    [Fact]
    public void Signs_Exact_ByteRange_And_Verifies_Timestamp()
    {
        using var key = RSA.Create(2048);
        using var cert = NewCertificate(key, "CN=Nguyễn Văn Kiểm");
        using var source = new MemoryStream();
        using (var pdf = new PdfDocument(new PdfWriter(source))) pdf.AddNewPage();
        var prepared = RemoteSignedPdf.Prepare(source.ToArray(), new SigningRegion(1, 30, 45, 180, 60),
            new[] { cert.Export(X509ContentType.Cert) });
        var signature = key.SignHash(prepared.RemoteDigest, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        var bytes = RemoteSignedPdf.Complete(prepared, signature, new LocalTimestamp());

        using var signed = new PdfDocument(new PdfReader(new MemoryStream(bytes)));
        var field = Assert.Single(new SignatureUtil(signed).GetSignatureNames());
        Assert.Equal(prepared.FieldName, field);
        var next = RemoteSignedPdf.Prepare(bytes, new SigningRegion(1, 30, 110, 180, 60),
            new[] { cert.Export(X509ContentType.Cert) });
        Assert.NotEqual(prepared.FieldName, next.FieldName);
        var nextSignature = key.SignHash(next.RemoteDigest, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var twiceSigned = RemoteSignedPdf.Complete(next, nextSignature, new LocalTimestamp());
        using var revised = new PdfDocument(new PdfReader(new MemoryStream(twiceSigned)));
        var signatures = new SignatureUtil(revised);
        Assert.Equal(2, signatures.GetSignatureNames().Count);
        Assert.True(signatures.ReadSignatureData(field).VerifySignatureIntegrityAndAuthenticity());
        signature[0] ^= 1;
        Assert.Throws<InvalidOperationException>(() => RemoteSignedPdf.Complete(prepared, signature, new LocalTimestamp()));
    }

    private static X509Certificate2 NewCertificate(RSA key, string subject, bool timestamp = false)
    {
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        if (timestamp)
            request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                new OidCollection { new("1.3.6.1.5.5.7.3.8") }, true));
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }

    private sealed class LocalTimestamp : TSAClientBouncyCastle
    {
        public LocalTimestamp() : base("https://tsa.example.test") { }

        public override byte[] GetTimeStampToken(byte[] imprint)
        {
            using var key = RSA.Create(2048);
            using var cert = NewCertificate(key, "CN=QA TSA", timestamp: true);
            var bcCert = new X509CertificateParser().ReadCertificate(cert.Export(X509ContentType.Cert));
            var privateKey = PrivateKeyFactory.CreateKey(key.ExportPkcs8PrivateKey());
            var generator = new TimeStampTokenGenerator(privateKey, bcCert, TspAlgorithms.Sha256, "1.2.3.4");
            generator.SetCertificates(CollectionUtilities.CreateStore(new[] { bcCert }));
            var requests = new TimeStampRequestGenerator();
            requests.SetCertReq(true);
            var query = requests.Generate(TspAlgorithms.Sha256, imprint);
            return generator.Generate(query, BigInteger.One, DateTime.UtcNow).GetEncoded();
        }
    }
}
