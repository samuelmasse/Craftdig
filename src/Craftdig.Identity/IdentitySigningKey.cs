namespace Craftdig;

public readonly record struct IdentitySigningKey(string KeyId, RSAParameters Parameters)
{
    public bool VerifySha256(ReadOnlySpan<byte> signingInput, ReadOnlySpan<byte> signature)
    {
        using var rsa = RSA.Create();
        rsa.ImportParameters(Parameters);
        return rsa.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }
}
