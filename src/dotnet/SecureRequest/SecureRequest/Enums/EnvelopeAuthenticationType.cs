
namespace SecureRequest.Enums;

/// <summary>
/// Define o mecanismo utilizado para autenticar os dados associados
/// ao envelope criptográfico.
/// </summary>
/// <remarks>
/// A autenticação protege a integridade dos dados e permite detectar
/// alterações não autorizadas na mensagem.
///
/// A implementação deve validar a compatibilidade entre o mecanismo
/// selecionado e o algoritmo criptográfico configurado.
/// </remarks>
public enum EnvelopeAuthenticationType
{
    /// <summary>
    /// Utiliza o mecanismo de autenticação nativo do algoritmo criptográfico.
    /// </summary>
    /// <remarks>
    /// No AES-256-GCM, a integridade e a autenticidade são garantidas
    /// pela própria operação de criptografia autenticada.
    /// </remarks>
    Algorithm = 0,

    /// <summary>
    /// Utiliza dados adicionais autenticados (AAD - Additional Authenticated Data).
    /// </summary>
    /// <remarks>
    /// Permite vincular informações externas ao processo de autenticação,
    /// sem incluir essas informações diretamente no conteúdo criptografado.
    ///
    /// No AES-GCM, o AAD é autenticado pelo próprio algoritmo.
    /// </remarks>
    Aad = 1,

    /// <summary>
    /// Utiliza HMAC como mecanismo adicional de autenticação.
    /// </summary>
    /// <remarks>
    /// Deve utilizar uma chave exclusiva ou derivada por um mecanismo
    /// criptograficamente seguro, como HKDF.
    ///
    /// A chave de criptografia não deve ser reutilizada diretamente
    /// como chave HMAC.
    /// </remarks>
    Hmac = 2,

    /// <summary>
    /// Utiliza um mecanismo de autenticação personalizado.
    /// </summary>
    /// <remarks>
    /// A implementação é responsabilidade do provedor personalizado
    /// registrado na biblioteca.
    /// </remarks>
    Custom = 3
}
