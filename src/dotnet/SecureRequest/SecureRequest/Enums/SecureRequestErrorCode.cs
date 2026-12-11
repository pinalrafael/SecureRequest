
namespace SecureRequest.Enums;

/// <summary>
/// Identifica os possíveis resultados de erro durante o processamento
/// de uma requisição protegida pelo SecureRequest.
/// </summary>
/// <remarks>
/// Os códigos são independentes das mensagens de erro apresentadas
/// ao usuário ou registradas nos logs.
///
/// Não devem ser utilizados para expor informações sensíveis sobre
/// chaves, conteúdo criptografado ou detalhes internos da operação.
/// </remarks>
public enum SecureRequestErrorCode
{
    /// <summary>
    /// Nenhum erro ocorreu durante o processamento.
    /// </summary>
    None = 0,

    /// <summary>
    /// O envelope recebido não possui uma estrutura válida.
    /// </summary>
    InvalidEnvelope = 1,

    /// <summary>
    /// A versão do envelope ou do protocolo não é suportada.
    /// </summary>
    UnsupportedVersion = 2,

    /// <summary>
    /// A chave identificada na requisição não foi encontrada
    /// na configuração do servidor.
    /// </summary>
    UnknownKey = 3,

    /// <summary>
    /// A chave configurada não atende aos requisitos do algoritmo selecionado.
    /// </summary>
    InvalidKey = 4,

    /// <summary>
    /// Não foi possível descriptografar o conteúdo recebido.
    /// </summary>
    /// <remarks>
    /// Pode ocorrer em caso de chave incorreta, dados alterados,
    /// nonce inválido ou falha na autenticação criptográfica.
    /// </remarks>
    DecryptionFailed = 5,

    /// <summary>
    /// O conteúdo descriptografado não corresponde à estrutura
    /// esperada do payload.
    /// </summary>
    InvalidPayload = 6,

    /// <summary>
    /// O timestamp informado na requisição é inválido.
    /// </summary>
    InvalidTimestamp = 7,

    /// <summary>
    /// A requisição ultrapassou o período de validade permitido.
    /// </summary>
    RequestExpired = 8,

    /// <summary>
    /// O identificador da requisição já foi utilizado anteriormente.
    /// </summary>
    /// <remarks>
    /// Indica uma possível tentativa de repetição de uma requisição
    /// previamente processada.
    /// </remarks>
    ReplayDetected = 9,

    /// <summary>
    /// O algoritmo criptográfico configurado não está disponível
    /// ou não possui implementação registrada.
    /// </summary>
    UnsupportedAlgorithm = 10,

    /// <summary>
    /// A configuração da biblioteca é inválida ou incompleta.
    /// </summary>
    InvalidConfiguration = 11,

    /// <summary>
    /// A autenticação dos dados associados ao envelope falhou.
    /// </summary>
    AuthenticationFailed = 12,

    /// <summary>
    /// The encryption operation failed.
    /// </summary>
    EncryptionFailed = 13
}
