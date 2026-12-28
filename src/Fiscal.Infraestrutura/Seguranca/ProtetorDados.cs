using System.Security.Cryptography;
using System.Text;

namespace Fiscal.Infraestrutura.Seguranca;

/// <summary>
/// Criptografa os dados pessoais gravados no banco. Como o mesmo texto gera um resultado diferente a cada vez,
/// as buscas por CNPJ e chave de acesso usam o hash.
/// </summary>
public class ProtetorDados
{
    private const int TamanhoMinimoChave = 32;

    private static readonly int TamanhoNonce = AesGcm.NonceByteSizes.MaxSize;
    private static readonly int TamanhoTag = AesGcm.TagByteSizes.MaxSize;

    private readonly byte[] _chaveCriptografia;
    private readonly byte[] _chaveHash;

    public ProtetorDados(string? chave)
    {
        if (chave is null || chave.Length < TamanhoMinimoChave)
        {
            throw new InvalidOperationException(
                $"Configure Criptografia:Chave com pelo menos {TamanhoMinimoChave} caracteres. Veja o README.");
        }

        var origem = Encoding.UTF8.GetBytes(chave);
        _chaveCriptografia = Derivar(origem, "criptografia");
        _chaveHash = Derivar(origem, "hash");
    }

    // Formato gravado: nonce + tag + conteúdo.
    public byte[] Criptografar(byte[] dados)
    {
        var saida = new byte[TamanhoNonce + TamanhoTag + dados.Length];
        var nonce = saida.AsSpan(0, TamanhoNonce);
        var tag = saida.AsSpan(TamanhoNonce, TamanhoTag);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_chaveCriptografia, TamanhoTag);
        aes.Encrypt(nonce, dados, saida.AsSpan(TamanhoNonce + TamanhoTag), tag);

        return saida;
    }

    public byte[] Descriptografar(byte[] protegido)
    {
        var nonce = protegido.AsSpan(0, TamanhoNonce);
        var tag = protegido.AsSpan(TamanhoNonce, TamanhoTag);
        var conteudo = protegido.AsSpan(TamanhoNonce + TamanhoTag);
        var dados = new byte[conteudo.Length];

        using var aes = new AesGcm(_chaveCriptografia, TamanhoTag);
        aes.Decrypt(nonce, conteudo, tag, dados);

        return dados;
    }

    public byte[] CriptografarTexto(string texto) => Criptografar(Encoding.UTF8.GetBytes(texto));

    public string DescriptografarTexto(byte[] protegido) => Encoding.UTF8.GetString(Descriptografar(protegido));

    public string Hash(string texto) =>
        Convert.ToHexString(HMACSHA256.HashData(_chaveHash, Encoding.UTF8.GetBytes(texto)));

    private static byte[] Derivar(byte[] origem, string uso) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, origem, 32, info: Encoding.UTF8.GetBytes(uso));
}
