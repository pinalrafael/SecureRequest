
using SecureRequest.Enums;

namespace SecureRequest.Configuration;

/// <summary>
/// Define as configurações gerais de funcionamento da biblioteca SecureRequest.
/// </summary>
/// <remarks>
/// Esta classe centraliza as opções utilizadas pelo cliente e pelo servidor
/// durante as operações de criptografia, descriptografia e validação.
///
/// As configurações devem ser definidas localmente em cada aplicação.
/// Informações como o algoritmo selecionado não são transmitidas
/// automaticamente nas requisições.
///
/// A configuração do cliente e do servidor deve ser compatível
/// para que ambos consigam processar as mensagens.
/// </remarks>
public sealed class SecureRequestOptions
{
    /// <summary>
    /// Define o algoritmo criptográfico utilizado.
    /// </summary>
    /// <remarks>
    /// O padrão é <see cref="SecureRequestAlgorithmType.Aes256Gcm"/>.
    /// A identificação do algoritmo permanece exclusivamente
    /// na configuração local.
    /// </remarks>
    public SecureRequestAlgorithmType Algorithm { get; set; }
        = SecureRequestAlgorithmType.Aes256Gcm;

    /// <summary>
    /// Define o formato utilizado para representar o envelope criptográfico.
    /// </summary>
    /// <remarks>
    /// O padrão é <see cref="EnvelopeFormatType.NamedComponents"/>.
    /// </remarks>
    public EnvelopeFormatType EnvelopeFormat { get; set; }
        = EnvelopeFormatType.NamedComponents;

    /// <summary>
    /// Define o mecanismo de autenticação utilizado no envelope.
    /// </summary>
    /// <remarks>
    /// O padrão é <see cref="EnvelopeAuthenticationType.Aad"/>.
    ///
    /// A compatibilidade dessa configuração depende do algoritmo
    /// criptográfico selecionado.
    /// </remarks>
    public EnvelopeAuthenticationType EnvelopeAuthentication { get; set; }
        = EnvelopeAuthenticationType.Aad;

    /// <summary>
    /// Obtém ou define a coleção de chaves criptográficas disponíveis.
    /// </summary>
    /// <remarks>
    /// Cada chave deve possuir um identificador exclusivo dentro
    /// da configuração.
    ///
    /// Quando existe apenas uma chave disponível, o identificador
    /// externo pode ser omitido do envelope, conforme a configuração.
    ///
    /// O servidor não deve tentar descriptografar uma requisição
    /// testando sucessivamente todas as chaves disponíveis.
    /// </remarks>
    public List<SecureRequestKey> Keys { get; set; } = [];

    /// <summary>
    /// Define o período máximo de validade de uma requisição.
    /// </summary>
    /// <remarks>
    /// O período é calculado pelo servidor a partir do timestamp
    /// de criação da requisição.
    ///
    /// O cliente não determina unilateralmente o prazo de validade.
    /// </remarks>
    public TimeSpan RequestLifetime { get; set; }
        = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Define a tolerância permitida para diferenças entre os relógios
    /// do cliente e do servidor.
    /// </summary>
    /// <remarks>
    /// Essa tolerância permite compensar pequenas diferenças de horário
    /// durante a validação do timestamp da requisição.
    /// </remarks>
    public TimeSpan AllowedClockSkew { get; set; }
        = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Indica se a proteção contra repetição de requisições deve ser exigida.
    /// </summary>
    /// <remarks>
    /// Quando habilitada, a implementação deverá utilizar um mecanismo
    /// de armazenamento capaz de consumir identificadores de requisição
    /// de forma atômica.
    ///
    /// O armazenamento em memória é adequado apenas para cenários
    /// de processo único, não sendo suficiente para ambientes distribuídos.
    /// </remarks>
    public bool RequireReplayProtection { get; set; } = true;

    /// <summary>
    /// Indica se o identificador da chave deve ser incluído
    /// externamente no envelope.
    /// </summary>
    /// <remarks>
    /// Quando existe apenas uma chave configurada, o identificador
    /// externo pode ser omitido.
    ///
    /// Quando existem múltiplas chaves, o identificador externo
    /// é necessário para selecionar a chave correta sem testar
    /// todas as chaves disponíveis.
    ///
    /// Independentemente da presença externa, o identificador interno
    /// da chave será validado após a descriptografia.
    /// </remarks>
    public bool IncludeKeyId { get; set; } = true;
}
