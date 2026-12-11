
namespace SecureRequest.Enums;

/// <summary>
/// Identifica o algoritmo criptográfico utilizado pela biblioteca SecureRequest.
/// </summary>
/// <remarks>
/// A seleção do algoritmo é realizada exclusivamente pela configuração local
/// do cliente e do servidor. Seu identificador não é transmitido no envelope
/// nem no payload da requisição.
/// </remarks>
public enum SecureRequestAlgorithmType
{
    /// <summary>
    /// Utiliza um algoritmo criptográfico personalizado, implementado por meio
    /// da abstração de algoritmos da biblioteca.
    /// </summary>
    Custom = 0,

    /// <summary>
    /// Utiliza AES-256-GCM para criptografia autenticada dos dados.
    /// </summary>
    /// <remarks>
    /// Requer uma chave de 256 bits, um nonce de 96 bits e uma tag de
    /// autenticação de 128 bits, conforme as especificações do AES-GCM.
    /// </remarks>
    Aes256Gcm = 1
}
