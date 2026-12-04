using System.Security.Cryptography;
using iText.Bouncycastleconnector;
using iText.Commons.Bouncycastle.Cert;
using iText.IO.Font;
using iText.Kernel.Font;
using Rectangle = iText.Kernel.Geom.Rectangle;
using iText.Kernel.Pdf;
using iText.Signatures;

namespace QLTBYT.API.Helpers;

public sealed record SigningRegion(int Page, float X, float Y, float Width, float Height);

public sealed record PreparedPrint(byte[] Pdf, byte[] DocumentDigest, byte[] RemoteDigest, IX509Certificate[] Chain, string FieldName);

public static class RemoteSignedPdf
{
    private const PdfSigner.CryptoStandard Standard = PdfSigner.CryptoStandard.CADES;

    public static PreparedPrint Prepare(byte[] pdf, SigningRegion region, byte[][] certificates)
    {
        ValidateRegion(pdf, region);
        var chain = certificates.Select(bytes =>
             BouncyCastleFactoryCreator.GetFactory().CreateX509Certificate(new MemoryStream(bytes))).ToArray();
        using var output = new MemoryStream();
        using var reader = new PdfReader(new MemoryStream(pdf));
        var signer = new PdfSigner(reader, output, new StampingProperties().UseAppendMode());
        var fieldName = signer.GetNewSigFieldName();
        signer.SetFieldName(fieldName);
        signer.SetPageNumber(region.Page);
        signer.SetPageRect(new Rectangle(region.X, region.Y, region.Width, region.Height));
        var fontPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "times.ttf");
        if (!File.Exists(fontPath))
            throw new InvalidOperationException("Máy chủ thiếu font Times New Roman để hiển thị chữ ký tiếng Việt.");
        var font = PdfFontFactory.CreateFont(fontPath, PdfEncodings.IDENTITY_H,
            PdfFontFactory.EmbeddingStrategy.FORCE_EMBEDDED);
        signer.GetSignatureAppearance()
            .SetCertificate(chain[0])
            .SetLayer2Font(font);
        var placeholder = new DigestContainer();
        signer.SignExternalContainer(placeholder, 32768);
        var documentDigest = placeholder.Digest!;
        var cms = new PdfPKCS7(null, chain, "SHA256", false);
        var attributes = cms.GetAuthenticatedAttributeBytes(documentDigest, Standard, null, null);
        return new(output.ToArray(), documentDigest, SHA256.HashData(attributes), chain, fieldName);
    }

    public static void ValidateRegion(byte[] pdf, SigningRegion region)
    {
        using var source = new PdfDocument(new PdfReader(new MemoryStream(pdf)));
        if (region.Page < 1 || region.Page > source.GetNumberOfPages() ||
            !float.IsFinite(region.X) || !float.IsFinite(region.Y) ||
            !float.IsFinite(region.Width) || !float.IsFinite(region.Height) ||
            region.Width < 20 || region.Height < 12)
            throw new InvalidOperationException("Vùng ký không hợp lệ hoặc quá nhỏ.");
        var bounds = source.GetPage(region.Page).GetCropBox();
        const float tolerance = 0.01f;
        if (region.X < bounds.GetLeft() - tolerance || region.Y < bounds.GetBottom() - tolerance ||
            region.X + region.Width > bounds.GetRight() + tolerance ||
            region.Y + region.Height > bounds.GetTop() + tolerance)
            throw new InvalidOperationException("Vùng ký nằm ngoài trang PDF.");
    }

    public static byte[] Complete(PreparedPrint prepared, byte[] signature, ITSAClient tsa)
    {
        var cms = new PdfPKCS7(null, prepared.Chain, "SHA256", false);
        var attributes = cms.GetAuthenticatedAttributeBytes(prepared.DocumentDigest, Standard, null, null);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(attributes), prepared.RemoteDigest))
            throw new InvalidOperationException("Mã băm chữ ký không khớp với phiên ký.");

        cms.SetExternalSignatureValue(signature, null, "RSA");
        var container = cms.GetEncodedPKCS7(prepared.DocumentDigest, Standard, tsa, null, null);
        using var output = new MemoryStream();
        using (var pdf = new PdfDocument(new PdfReader(new MemoryStream(prepared.Pdf))))
            PdfSigner.SignDeferred(pdf, prepared.FieldName, output, new CmsContainer(prepared.DocumentDigest, container));

        var result = output.ToArray();
        using var signed = new PdfDocument(new PdfReader(new MemoryStream(result)));
        var signatures = new SignatureUtil(signed);
        var verification = signatures.ReadSignatureData(prepared.FieldName);
        if (!signatures.SignatureCoversWholeDocument(prepared.FieldName) ||
            !verification.VerifySignatureIntegrityAndAuthenticity() ||
            verification.GetTimeStampTokenInfo() is null || !verification.VerifyTimestampImprint())
            throw new InvalidOperationException("Không xác minh được chữ ký PDF hoặc dấu thời gian.");
        return result;
    }

    private sealed class DigestContainer : ExternalBlankSignatureContainer
    {
        public DigestContainer() : base(PdfName.Adobe_PPKLite, PdfName.ETSI_CAdES_DETACHED) { }
        public byte[]? Digest { get; private set; }

        public override byte[] Sign(Stream data)
        {
            Digest = SHA256.HashData(data);
            return Array.Empty<byte>();
        }
    }

    private sealed class CmsContainer : IExternalSignatureContainer
    {
        private readonly byte[] _digest;
        private readonly byte[] _cms;

        public CmsContainer(byte[] digest, byte[] cms) => (_digest, _cms) = (digest, cms);

        public byte[] Sign(Stream data)
        {
            if (!CryptographicOperations.FixedTimeEquals(_digest, SHA256.HashData(data)))
                throw new InvalidOperationException("Nội dung PDF thay đổi trong phiên ký.");
            return _cms;
        }

        public void ModifySigningDictionary(PdfDictionary signDic) { }
    }
}
