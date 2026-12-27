using System.Security.Cryptography;
using Raqam.Application.PushNotifications;

namespace Raqam.Api.Services.Push;

public sealed class WebPushOptions
{
    public bool Enabled { get; set; }
    public bool WorkerEnabled { get; set; }
    public int IntervalSeconds { get; set; } = 60;
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public string Subject { get; set; } = "";

    public bool IsValid()
    {
        if (IntervalSeconds is < 30 or > 3600 || WorkerEnabled && !Enabled) return false;
        if (!Enabled) return true;
        if (!BrowserPushValidation.TryDecode(PublicKey, 65, out var point) || point[0] != 4
            || !BrowserPushValidation.TryDecode(PrivateKey, 32, out var secret)
            || !Uri.TryCreate(Subject, UriKind.Absolute, out var subject)
            || subject.Scheme is not ("mailto" or "https")) return false;
        try
        {
            var publicParameters = new ECParameters { Curve = ECCurve.NamedCurves.nistP256,
                Q = new ECPoint { X = point[1..33], Y = point[33..65] } };
            using var verifier = ECDsa.Create(publicParameters);
            var privateParameters = publicParameters;
            privateParameters.D = secret;
            using var signer = ECDsa.Create(privateParameters);
            var challenge = "Raqam Web Push key validation"u8.ToArray();
            return verifier.VerifyData(challenge, signer.SignData(challenge, HashAlgorithmName.SHA256), HashAlgorithmName.SHA256);
        }
        catch (Exception e) when (e is CryptographicException or ArgumentException) { return false; }
    }
}
