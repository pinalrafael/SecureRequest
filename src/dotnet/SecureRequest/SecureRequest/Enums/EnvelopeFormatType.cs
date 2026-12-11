
namespace SecureRequest.Enums;

/// <summary>
/// Define o formato de serialização utilizado pelo envelope criptográfico.
/// </summary>
/// <remarks>
/// O formato determina como os componentes externos da mensagem são
/// organizados e identificados antes da codificação para transporte.
/// </remarks>
public enum EnvelopeFormatType
{
    /// <summary>
    /// Utiliza componentes identificados individualmente por seus nomes.
    /// </summary>
    /// <remarks>
    /// Exemplo de representação:
    /// SR1|KEY_2026_01|ct=BASE64URL|iv=BASE64URL|tag=BASE64URL
    ///
    /// A identificação dos componentes permite que sua ordem não tenha
    /// significado semântico dentro do protocolo.
    /// </remarks>
    NamedComponents = 0
}
